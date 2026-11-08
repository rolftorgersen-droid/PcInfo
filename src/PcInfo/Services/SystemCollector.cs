using System.Globalization;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using PcInfo.Infrastructure;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>
/// Samlar in information om datorn via WMI, registret och Win32. Allt är feltåligt:
/// det som inte går att läsa (t.ex. utan administratörsrättigheter) lämnas tomt.
/// </summary>
public static class SystemCollector
{
    public static async Task<RawData> CollectAsync(IProgress<string>? progress = null)
    {
        var raw = new RawData { Collected = DateTime.Now };

        // Långsamma delar körs parallellt.
        var machineTask = Task.Run(() => { progress?.Report("Läser Windows och moderkort…"); return CollectMachine(); });
        var cpuTask = Task.Run(() => { progress?.Report("Läser processor…"); return CollectCpu(); });
        var gpuTask = Task.Run(() => { progress?.Report("Läser grafikkort…"); return CollectGpus(); });
        var monitorTask = Task.Run(CollectMonitors);
        var memTask = Task.Run(() => { progress?.Report("Läser minne…"); return CollectMemory(); });
        var diskTask = Task.Run(() => { progress?.Report("Läser diskar…"); return CollectDisks(); });
        var secTask = Task.Run(() => { progress?.Report("Kontrollerar säkerhet…"); return CollectSecurity(); });
        var netTask = Task.Run(CollectNetwork);
        var batTask = Task.Run(CollectBattery);
        var activationTask = Task.Run(ReadActivation);
        var updateTask = Task.Run(ReadLastUpdate);

        await Task.WhenAll(machineTask, cpuTask, gpuTask, monitorTask, memTask, diskTask, secTask, netTask, batTask, activationTask, updateTask);

        raw.Machine = machineTask.Result;
        raw.Machine.Activated = activationTask.Result;
        (raw.Machine.LastUpdate, raw.Machine.LastUpdateId) = updateTask.Result;
        raw.Cpu = cpuTask.Result;
        raw.Gpus = gpuTask.Result;
        raw.Monitors = monitorTask.Result;
        raw.Memory = memTask.Result;
        (raw.Disks, raw.Volumes) = diskTask.Result;
        raw.Security = secTask.Result;
        raw.Network = netTask.Result;
        raw.Battery = batTask.Result;
        if (raw.Battery.Present) raw.Machine.IsLaptop = true;
        return raw;
    }

    // =====================================================================
    //  Dator, Windows, moderkort, BIOS
    // =====================================================================

    private const string CurrentVersionKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    private static MachineData CollectMachine()
    {
        var m = new MachineData
        {
            ComputerName = Environment.MachineName,
            UserName = Environment.UserName,
            TimeZone = TimeZoneInfo.Local.DisplayName,
        };

        var cs = Wmi.First("SELECT Manufacturer, Model, Domain, PartOfDomain, Workgroup, SystemFamily FROM Win32_ComputerSystem");
        m.Manufacturer = Clean(Wmi.Str(cs, "Manufacturer"));
        m.Model = Clean(Wmi.Str(cs, "Model"));
        m.Domain = Wmi.Bool(cs, "PartOfDomain") == true ? Wmi.Str(cs, "Domain") : $"{Wmi.Str(cs, "Workgroup")} (arbetsgrupp)";

        // Chassi
        var enc = Wmi.First("SELECT ChassisTypes FROM Win32_SystemEnclosure");
        if (Wmi.Raw(enc, "ChassisTypes") is ushort[] { Length: > 0 } types)
        {
            int t = types[0];
            m.IsLaptop = t is 8 or 9 or 10 or 11 or 12 or 14 or 18 or 21 or 30 or 31 or 32;
            m.ChassisType = t switch
            {
                3 or 4 or 5 or 6 or 7 or 15 or 16 or 35 or 36 => "Stationär",
                8 or 9 or 10 or 14 => "Bärbar",
                30 => "Surfplatta",
                31 or 32 => "Bärbar (2-i-1)",
                13 => "Allt-i-ett",
                17 or 23 or 28 => "Server",
                _ => "",
            };
        }

        // Windows
        var os = Wmi.First("SELECT Caption, OSArchitecture, BuildNumber, InstallDate, LastBootUpTime, MUILanguages FROM Win32_OperatingSystem");
        m.OsName = Wmi.Str(os, "Caption").Replace("Microsoft ", "");
        m.OsArchitecture = Wmi.Str(os, "OSArchitecture");
        m.InstallDate = Wmi.Date(os, "InstallDate");
        m.LastBoot = Wmi.Date(os, "LastBootUpTime");
        if (m.LastBoot is { } boot) m.Uptime = DateTime.Now - boot;
        else m.Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);

        m.OsDisplayVersion = Native.RegStr(RegistryHive.LocalMachine, CurrentVersionKey, "DisplayVersion");
        if (m.OsDisplayVersion.Length == 0)
            m.OsDisplayVersion = Native.RegStr(RegistryHive.LocalMachine, CurrentVersionKey, "ReleaseId");
        m.OsEdition = Native.RegStr(RegistryHive.LocalMachine, CurrentVersionKey, "EditionID");
        int.TryParse(Native.RegStr(RegistryHive.LocalMachine, CurrentVersionKey, "CurrentBuildNumber"), out var build);
        if (build == 0) int.TryParse(Wmi.Str(os, "BuildNumber"), out build);
        m.BuildNumber = build;
        m.Ubr = Native.RegInt(RegistryHive.LocalMachine, CurrentVersionKey, "UBR") ?? 0;
        if (m.OsName.Length == 0)
            m.OsName = Native.RegStr(RegistryHive.LocalMachine, CurrentVersionKey, "ProductName");
        // ProductName säger "Windows 10" även på Windows 11 – rätta om det behövs.
        if (m.IsWindows11 && m.OsName.Contains("Windows 10"))
            m.OsName = m.OsName.Replace("Windows 10", "Windows 11");
        m.OsLanguage = CultureInfo.InstalledUICulture.DisplayName;

        // Väntande omstart
        m.PendingReboot =
            Native.KeyExists(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") ||
            Native.KeyExists(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");

        // Energischema
        ReadPowerPlan(m);

        // Moderkort & BIOS
        var board = Wmi.First("SELECT Manufacturer, Product FROM Win32_BaseBoard");
        m.BoardManufacturer = Clean(Wmi.Str(board, "Manufacturer"));
        m.BoardProduct = Clean(Wmi.Str(board, "Product"));
        var bios = Wmi.First("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS");
        m.BiosVendor = Clean(Wmi.Str(bios, "Manufacturer"));
        m.BiosVersion = Wmi.Str(bios, "SMBIOSBIOSVersion");
        m.BiosDate = Wmi.Date(bios, "ReleaseDate");
        m.FirmwareType = Native.FirmwareType();
        var sb = Native.RegInt(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled");
        if (sb is not null) m.SecureBoot = sb == 1;
        else if (m.FirmwareType.StartsWith("BIOS")) m.SecureBoot = false;

        // Autostart
        ReadStartup(m);
        return m;
    }

    private static void ReadPowerPlan(MachineData m)
    {
        const string key = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
        var guid = Native.RegStr(RegistryHive.LocalMachine, key, "ActivePowerScheme").ToLowerInvariant();
        if (guid.Length == 0) return;
        m.PowerSaver = guid == "a1841308-3541-4fab-bc81-f71556f20b4a";
        m.PowerPlan = guid switch
        {
            "381b4222-f694-41f0-9685-ff5bb260df2e" => "Balanserat",
            "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" => "Hög prestanda",
            "a1841308-3541-4fab-bc81-f71556f20b4a" => "Energisparläge",
            "e9a42b02-d5df-448d-aa00-03f14749eb61" => "Ultimate Performance",
            _ => "",
        };
        if (m.PowerPlan.Length == 0)
        {
            // Eget schema: FriendlyName ser ut som "@%SystemRoot%\...,-123,Mitt schema"
            var name = Native.RegStr(RegistryHive.LocalMachine, $@"{key}\{guid}", "FriendlyName");
            m.PowerPlan = name.Contains(',') ? name[(name.LastIndexOf(',') + 1)..] : name;
        }
    }

    private static void ReadStartup(MachineData m)
    {
        const string run = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        const string approved = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";

        void FromKey(RegistryHive hive, RegistryView view, string approvedSub)
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var key = root.OpenSubKey(run);
                if (key is null) return;
                foreach (var name in key.GetValueNames())
                {
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    if (IsDisabled(hive, $@"{approved}\{approvedSub}", name)) continue;
                    if (!m.StartupItems.Contains(name)) m.StartupItems.Add(name);
                }
            }
            catch
            {
                // ignoreras
            }
        }

        FromKey(RegistryHive.CurrentUser, RegistryView.Default, "Run");
        FromKey(RegistryHive.LocalMachine, RegistryView.Registry64, "Run");
        FromKey(RegistryHive.LocalMachine, RegistryView.Registry32, "Run32");

        foreach (var (folder, hive) in new[]
        {
            (Environment.GetFolderPath(Environment.SpecialFolder.Startup), RegistryHive.CurrentUser),
            (Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), RegistryHive.LocalMachine),
        })
        {
            try
            {
                if (!Directory.Exists(folder)) continue;
                foreach (var file in Directory.GetFiles(folder))
                {
                    var fn = System.IO.Path.GetFileName(file);
                    if (fn.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    if (IsDisabled(hive, $@"{approved}\StartupFolder", fn)) continue;
                    m.StartupItems.Add(System.IO.Path.GetFileNameWithoutExtension(file));
                }
            }
            catch
            {
                // ignoreras
            }
        }
    }

    /// <summary>Aktivitetshanteraren markerar avstängda autostartposter med udda första byte i StartupApproved.</summary>
    private static bool IsDisabled(RegistryHive hive, string path, string name) =>
        Native.Reg(hive, path, name) is byte[] { Length: > 0 } b && (b[0] & 1) == 1;

    private static bool? ReadActivation()
    {
        var o = Wmi.First(
            "SELECT LicenseStatus FROM SoftwareLicensingProduct WHERE ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL");
        return o is null ? null : Wmi.Int(o, "LicenseStatus") == 1;
    }

    private static (DateTime?, string?) ReadLastUpdate()
    {
        DateTime? best = null;
        string? id = null;
        foreach (var o in Wmi.Query("SELECT HotFixID, InstalledOn FROM Win32_QuickFixEngineering"))
        {
            var s = Wmi.Str(o, "InstalledOn");
            if (s.Length == 0) continue;
            if (!DateTime.TryParseExact(s, ["M/d/yyyy", "MM/dd/yyyy", "yyyy-MM-dd", "d.M.yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                && !DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out d))
                continue;
            if (d > DateTime.Now.AddDays(1)) continue;
            if (best is null || d > best) { best = d; id = Wmi.Str(o, "HotFixID"); }
        }
        return (best, id);
    }

    // =====================================================================
    //  Processor
    // =====================================================================

    private static CpuData CollectCpu()
    {
        var c = new CpuData();
        var cpus = Wmi.Query("SELECT Name, Manufacturer, SocketDesignation, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, CurrentClockSpeed, L2CacheSize, L3CacheSize, LoadPercentage, VirtualizationFirmwareEnabled, Architecture FROM Win32_Processor");
        if (cpus.Count == 0)
        {
            c.Threads = Environment.ProcessorCount;
            return c;
        }

        var p = cpus[0];
        c.Sockets = cpus.Count;
        c.Name = System.Text.RegularExpressions.Regex.Replace(Wmi.Str(p, "Name"), @"\s+", " ");
        c.Manufacturer = Wmi.Str(p, "Manufacturer") switch
        {
            "GenuineIntel" => "Intel",
            "AuthenticAMD" => "AMD",
            var x => x,
        };
        c.Socket = Wmi.Str(p, "SocketDesignation");
        c.Cores = cpus.Sum(x => Wmi.Int(x, "NumberOfCores"));
        c.Threads = cpus.Sum(x => Wmi.Int(x, "NumberOfLogicalProcessors"));
        c.MaxMhz = Wmi.Int(p, "MaxClockSpeed");
        c.CurrentMhz = Wmi.Int(p, "CurrentClockSpeed");
        c.L2Kb = Wmi.Long(p, "L2CacheSize");
        c.L3Kb = Wmi.Long(p, "L3CacheSize");
        c.LoadPercent = Wmi.IntOrNull(p, "LoadPercentage");
        c.VirtualizationEnabled = Wmi.Bool(p, "VirtualizationFirmwareEnabled");
        c.Architecture = Wmi.Int(p, "Architecture") switch
        {
            0 => "x86",
            5 => "ARM",
            9 => "x64",
            12 => "ARM64",
            _ => "",
        };

        // När Hyper-V/VBS är igång rapporterar WMI ofta "Av" för virtualisering trots att den används.
        if (c.VirtualizationEnabled == false)
        {
            var hv = Wmi.First("SELECT HypervisorPresent FROM Win32_ComputerSystem");
            if (Wmi.Bool(hv, "HypervisorPresent") == true) c.VirtualizationEnabled = true;
        }
        return c;
    }

    // =====================================================================
    //  Grafik och skärmar
    // =====================================================================

    private static List<GpuData> CollectGpus()
    {
        var list = new List<GpuData>();
        var regMemory = ReadGpuMemoryFromRegistry();

        foreach (var o in Wmi.Query("SELECT Name, AdapterCompatibility, VideoProcessor, DriverVersion, DriverDate, AdapterRAM, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate, Status, PNPDeviceID FROM Win32_VideoController"))
        {
            var g = new GpuData
            {
                Name = Wmi.Str(o, "Name"),
                Vendor = Wmi.Str(o, "AdapterCompatibility"),
                Processor = Wmi.Str(o, "VideoProcessor"),
                DriverVersion = Wmi.Str(o, "DriverVersion"),
                DriverDate = Wmi.Date(o, "DriverDate"),
                MemoryBytes = Wmi.Long(o, "AdapterRAM"),
                Width = Wmi.Int(o, "CurrentHorizontalResolution"),
                Height = Wmi.Int(o, "CurrentVerticalResolution"),
                RefreshRate = Wmi.Int(o, "CurrentRefreshRate"),
                Status = Wmi.Str(o, "Status"),
            };
            if (g.Name.Length == 0) continue;

            // AdapterRAM är 32-bitars och visar max 4 GB – registret har rätt värde.
            if (regMemory.TryGetValue(g.Name, out var mem) && mem > g.MemoryBytes) g.MemoryBytes = mem;

            g.IsBasicDriver = g.Name.Contains("Microsoft Basic Display", StringComparison.OrdinalIgnoreCase)
                              || g.Name.Contains("Microsoft Basic Render", StringComparison.OrdinalIgnoreCase);
            var pnp = Wmi.Str(o, "PNPDeviceID");
            g.IsVirtual = g.Name.Contains("Virtual", StringComparison.OrdinalIgnoreCase)
                          || g.Name.Contains("Remote Display", StringComparison.OrdinalIgnoreCase)
                          || g.Name.Contains("Parsec", StringComparison.OrdinalIgnoreCase)
                          || pnp.StartsWith("ROOT\\", StringComparison.OrdinalIgnoreCase);
            list.Add(g);
        }

        // Riktiga grafikkort först, största minnet först.
        return list.OrderBy(g => g.IsVirtual).ThenByDescending(g => g.MemoryBytes).ToList();
    }

    private static Dictionary<string, long> ReadGpuMemoryFromRegistry()
    {
        var result = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        const string cls = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        try
        {
            using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = root.OpenSubKey(cls);
            if (key is null) return result;
            foreach (var sub in key.GetSubKeyNames())
            {
                if (sub.Length != 4 || !sub.All(char.IsDigit)) continue;
                try
                {
                    using var k = key.OpenSubKey(sub);
                    var desc = k?.GetValue("DriverDesc")?.ToString();
                    if (string.IsNullOrEmpty(desc)) continue;
                    long size = k!.GetValue("HardwareInformation.qwMemorySize") switch
                    {
                        long l => l,
                        byte[] b when b.Length >= 8 => BitConverter.ToInt64(b, 0),
                        byte[] b when b.Length >= 4 => BitConverter.ToUInt32(b, 0),
                        int i => (uint)i,
                        _ => 0,
                    };
                    if (size == 0)
                    {
                        size = k.GetValue("HardwareInformation.MemorySize") switch
                        {
                            byte[] b when b.Length >= 4 => BitConverter.ToUInt32(b, 0),
                            int i => (uint)i,
                            long l => l,
                            _ => 0,
                        };
                    }
                    if (size > 0 && (!result.TryGetValue(desc, out var old) || size > old)) result[desc] = size;
                }
                catch
                {
                    // ignoreras
                }
            }
        }
        catch
        {
            // ignoreras
        }
        return result;
    }

    private static List<MonitorData> CollectMonitors()
    {
        var list = new List<MonitorData>();
        foreach (var o in Wmi.Query("SELECT UserFriendlyName, ManufacturerName, YearOfManufacture FROM WmiMonitorID", Wmi.RootWmi))
        {
            var name = DecodeWmiString(Wmi.Raw(o, "UserFriendlyName"));
            var maker = DecodeWmiString(Wmi.Raw(o, "ManufacturerName"));
            var year = Wmi.IntOrNull(o, "YearOfManufacture");
            list.Add(new MonitorData
            {
                Name = name.Length > 0 ? name : "Skärm",
                Manufacturer = maker,
                Year = year is > 1990 ? year : null,
            });
        }
        return list;
    }

    private static string DecodeWmiString(object? v) => v switch
    {
        ushort[] a => new string(a.TakeWhile(c => c != 0).Select(c => (char)c).ToArray()).Trim(),
        byte[] a => new string(a.TakeWhile(c => c != 0).Select(c => (char)c).ToArray()).Trim(),
        _ => "",
    };

    // =====================================================================
    //  Minne
    // =====================================================================

    private static MemoryData CollectMemory()
    {
        var m = new MemoryData();
        var cs = Wmi.First("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
        m.Total = Wmi.Long(cs, "TotalPhysicalMemory");
        var os = Wmi.First("SELECT FreePhysicalMemory, TotalVirtualMemorySize, FreeVirtualMemory FROM Win32_OperatingSystem");
        m.Available = Wmi.Long(os, "FreePhysicalMemory") * 1024;
        m.CommitLimit = Wmi.Long(os, "TotalVirtualMemorySize") * 1024;
        m.CommitTotal = m.CommitLimit - Wmi.Long(os, "FreeVirtualMemory") * 1024;

        if (m.Total == 0)
        {
            var gc = GC.GetGCMemoryInfo();
            m.Total = gc.TotalAvailableMemoryBytes;
        }

        foreach (var o in Wmi.Query("SELECT DeviceLocator, BankLabel, Manufacturer, PartNumber, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, MemoryType, FormFactor FROM Win32_PhysicalMemory"))
        {
            var mod = new MemoryModule
            {
                Slot = Wmi.Str(o, "DeviceLocator"),
                Manufacturer = MemoryVendor(Wmi.Str(o, "Manufacturer")),
                PartNumber = Wmi.Str(o, "PartNumber"),
                Capacity = Wmi.Long(o, "Capacity"),
                Speed = Wmi.Int(o, "Speed"),
                ConfiguredSpeed = Wmi.Int(o, "ConfiguredClockSpeed"),
            };
            var type = Wmi.Int(o, "SMBIOSMemoryType");
            if (type == 0) type = Wmi.Int(o, "MemoryType");
            mod.Type = type switch
            {
                20 => "DDR",
                21 => "DDR2",
                24 => "DDR3",
                26 => "DDR4",
                27 => "LPDDR",
                28 => "LPDDR2",
                29 => "LPDDR3",
                30 => "LPDDR4",
                34 => "DDR5",
                35 => "LPDDR5",
                _ => "",
            };
            mod.FormFactor = Wmi.Int(o, "FormFactor") switch
            {
                8 => "DIMM",
                12 => "SO-DIMM",
                13 => "Inlött",
                _ => "",
            };
            if (mod.Slot.Length == 0) mod.Slot = Wmi.Str(o, "BankLabel");
            m.Modules.Add(mod);
        }

        foreach (var o in Wmi.Query("SELECT MemoryDevices, MaxCapacityEx, MaxCapacity, Use FROM Win32_PhysicalMemoryArray"))
        {
            if (Wmi.Int(o, "Use") is not (3 or 0)) continue; // 3 = systemminne
            m.Slots += Wmi.Int(o, "MemoryDevices");
            var maxKb = Wmi.Long(o, "MaxCapacityEx");
            if (maxKb == 0) maxKb = Wmi.Long(o, "MaxCapacity");
            m.MaxCapacity += maxKb * 1024;
        }
        return m;
    }

    private static string MemoryVendor(string raw)
    {
        // Vissa datorer anger JEDEC-kod i stället för namn.
        var s = raw.Trim();
        return s.ToUpperInvariant() switch
        {
            "80CE" or "CE00" or "00CE" => "Samsung",
            "80AD" or "AD00" or "00AD" => "SK hynix",
            "802C" or "2C00" or "002C" => "Micron",
            "859B" or "9B05" => "Crucial",
            "0198" or "9801" => "Kingston",
            "04CD" or "CD04" => "G.Skill",
            "029E" or "9E02" => "Corsair",
            "UNKNOWN" or "" => "",
            _ => s,
        };
    }

    // =====================================================================
    //  Lagring
    // =====================================================================

    private static (List<DiskData>, List<VolumeData>) CollectDisks()
    {
        var disks = new List<DiskData>();
        var systemLetter = System.IO.Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\', ':').ToUpperInvariant() ?? "C";

        // Vilken disk ligger systemenheten på?
        int systemDisk = -1;
        foreach (var p in Wmi.Query("SELECT DiskNumber, DriveLetter FROM MSFT_Partition", Wmi.Storage))
        {
            var letter = Wmi.Raw(p, "DriveLetter");
            var ch = letter switch
            {
                char c => c,
                ushort u => (char)u,
                _ => '\0',
            };
            if (char.ToUpperInvariant(ch).ToString() == systemLetter) systemDisk = Wmi.Int(p, "DiskNumber");
        }

        foreach (var o in Wmi.Query("SELECT DeviceId, FriendlyName, MediaType, BusType, Size, HealthStatus, FirmwareVersion, SpindleSpeed FROM MSFT_PhysicalDisk", Wmi.Storage))
        {
            var d = new DiskData
            {
                Name = Wmi.Str(o, "FriendlyName"),
                Size = Wmi.Long(o, "Size"),
                Firmware = Wmi.Str(o, "FirmwareVersion"),
            };
            int.TryParse(Wmi.Str(o, "DeviceId"), out var num);
            d.Number = num;
            var bus = Wmi.Int(o, "BusType");
            d.BusType = bus switch
            {
                1 => "SCSI",
                3 => "ATA",
                6 => "Fibre Channel",
                7 => "USB",
                8 => "RAID",
                9 => "iSCSI",
                10 => "SAS",
                11 => "SATA",
                12 => "SD-kort",
                13 => "MMC",
                15 => "Fillagrad virtuell",
                16 => "Lagringsutrymme",
                17 => "NVMe",
                _ => "",
            };
            var media = Wmi.Int(o, "MediaType");
            d.MediaType = media switch
            {
                3 => "HDD",
                4 => bus == 17 ? "NVMe SSD" : "SSD",
                5 => "SCM",
                _ => bus == 17 ? "NVMe SSD" : Wmi.Long(o, "SpindleSpeed") > 0 ? "HDD" : "",
            };
            var health = Wmi.Int(o, "HealthStatus");
            d.Health = health switch { 0 => "Frisk", 1 => "Varning", 2 => "Ej frisk", _ => "Okänd" };
            d.IsHealthy = health is 0 or 5;
            d.IsSystemDisk = num == systemDisk;

            // Temperatur och slitage kräver oftast administratörsrättigheter.
            if (o is ManagementObject mo)
            {
                try
                {
                    foreach (var rc in mo.GetRelated("MSFT_StorageReliabilityCounter"))
                    {
                        var t = Wmi.Int(rc, "Temperature");
                        if (t is > 0 and < 120) d.TemperatureC = t;
                        var w = Wmi.IntOrNull(rc, "Wear");
                        if (w is >= 0 and <= 100 && (w > 0 || d.IsSsd)) d.WearPercent = w;
                        var h = Wmi.Long(rc, "PowerOnHours");
                        if (h > 0) d.PowerOnHours = h;
                    }
                }
                catch
                {
                    // Kräver admin – ignoreras.
                }
            }
            disks.Add(d);
        }

        // Reserv om Storage-WMI saknas.
        if (disks.Count == 0)
        {
            foreach (var o in Wmi.Query("SELECT Index, Model, Size, InterfaceType, MediaType, Status FROM Win32_DiskDrive"))
            {
                disks.Add(new DiskData
                {
                    Number = Wmi.Int(o, "Index"),
                    Name = Wmi.Str(o, "Model"),
                    Size = Wmi.Long(o, "Size"),
                    BusType = Wmi.Str(o, "InterfaceType"),
                    Health = Wmi.Str(o, "Status") == "OK" ? "Frisk" : Wmi.Str(o, "Status"),
                    IsHealthy = Wmi.Str(o, "Status") is "OK" or "",
                });
            }
        }

        var volumes = new List<VolumeData>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType is not (DriveType.Fixed or DriveType.Removable)) continue;
                var letter = drive.Name.TrimEnd('\\');
                volumes.Add(new VolumeData
                {
                    Letter = letter,
                    Label = drive.VolumeLabel,
                    FileSystem = drive.DriveFormat,
                    DriveType = drive.DriveType == DriveType.Fixed ? "Lokal disk" : "Flyttbar",
                    Total = drive.TotalSize,
                    Free = drive.AvailableFreeSpace,
                    IsSystem = letter.TrimEnd(':').Equals(systemLetter, StringComparison.OrdinalIgnoreCase),
                });
            }
            catch
            {
                // Enheten är inte tillgänglig.
            }
        }

        return (disks.OrderByDescending(d => d.IsSystemDisk).ThenBy(d => d.Number).ToList(), volumes);
    }

    // =====================================================================
    //  Säkerhet
    // =====================================================================

    private static SecurityData CollectSecurity()
    {
        var s = new SecurityData { IsAdmin = Native.IsAdmin() };

        // Antivirus registrerade i Windows Säkerhetscenter
        foreach (var o in Wmi.Query("SELECT displayName, productState FROM AntiVirusProduct", Wmi.SecurityCenter))
        {
            var state = Wmi.Long(o, "productState");
            s.Antivirus.Add(new AvProduct
            {
                Name = Wmi.Str(o, "displayName"),
                Enabled = ((state >> 12) & 0xF) is 1 or 3,
                UpToDate = ((state >> 4) & 0xF) == 0,
            });
        }
        foreach (var o in Wmi.Query("SELECT displayName FROM FirewallProduct", Wmi.SecurityCenter))
            s.FirewallProducts.Add(Wmi.Str(o, "displayName"));

        // Microsoft Defender
        var def = Wmi.First("SELECT AntivirusEnabled, RealTimeProtectionEnabled, AntivirusSignatureAge, QuickScanAge FROM MSFT_MpComputerStatus", Wmi.Defender);
        if (def is not null)
        {
            s.DefenderEnabled = Wmi.Bool(def, "AntivirusEnabled");
            s.DefenderRealtime = Wmi.Bool(def, "RealTimeProtectionEnabled");
            var sig = Wmi.Long(def, "AntivirusSignatureAge");
            if (sig is >= 0 and < 10000) s.SignatureAgeDays = (int)sig;
            var scan = Wmi.Long(def, "QuickScanAge");
            if (scan is >= 0 and < 10000) s.QuickScanAgeDays = (int)scan;
        }

        // Brandvägg
        const string fw = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy";
        s.FirewallDomain = ToBool(Native.RegInt(RegistryHive.LocalMachine, $@"{fw}\DomainProfile", "EnableFirewall"));
        s.FirewallPrivate = ToBool(Native.RegInt(RegistryHive.LocalMachine, $@"{fw}\StandardProfile", "EnableFirewall"));
        s.FirewallPublic = ToBool(Native.RegInt(RegistryHive.LocalMachine, $@"{fw}\PublicProfile", "EnableFirewall"));

        // UAC
        s.Uac = ToBool(Native.RegInt(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA"));

        // TPM
        (s.TpmPresent, s.TpmVersion) = Native.Tpm();

        // BitLocker på systemenheten
        ReadBitLocker(s);
        return s;
    }

    private static bool? ToBool(int? v) => v is null ? null : v != 0;

    private static void ReadBitLocker(SecurityData s)
    {
        var drive = (System.IO.Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\").TrimEnd('\\');

        // Med admin: WMI ger exakt status.
        if (s.IsAdmin)
        {
            var v = Wmi.First($"SELECT ProtectionStatus FROM Win32_EncryptableVolume WHERE DriveLetter='{drive}'",
                @"root\CIMV2\Security\MicrosoftVolumeEncryption");
            if (v is not null)
            {
                var st = Wmi.Int(v, "ProtectionStatus");
                s.BitLockerOn = st == 1;
                s.BitLocker = st switch { 0 => "Av", 1 => "På", _ => "Okänt" };
                return;
            }
        }

        // Utan admin: Utforskarens egenskap System.Volume.BitLockerProtection.
        var value = Native.RunSta<int?>(() =>
        {
            var type = Type.GetTypeFromProgID("Shell.Application");
            if (type is null) return null;
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic? item = shell.NameSpace(17)?.ParseName(drive);
            if (item is null) return null;
            object? p = item.ExtendedProperty("System.Volume.BitLockerProtection");
            if (p is null) return null;
            return Convert.ToInt32(p);
        });

        (bool? on, string text) result = value switch
        {
            1 or 3 or 5 => (true, "På"),
            6 => (true, "På (låst)"),
            2 => (false, "Av"),
            4 => (false, "Pausad"),
            0 => (false, "Stöds inte"),
            _ => (null, ""),
        };
        s.BitLockerOn = result.on;
        s.BitLocker = result.text;
    }

    // =====================================================================
    //  Nätverk
    // =====================================================================

    private static List<NetworkAdapterData> CollectNetwork()
    {
        var list = new List<NetworkAdapterData>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var ip = nic.GetIPProperties();
                var v4 = ip.UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString()).ToList();
                if (v4.Count == 0) continue;
                var wireless = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
                list.Add(new NetworkAdapterData
                {
                    Name = nic.Name,
                    Description = nic.Description,
                    IsWireless = wireless,
                    Type = wireless ? "Wi-Fi" : nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? "Ethernet" : nic.NetworkInterfaceType.ToString(),
                    Mac = Format.Mac(nic.GetPhysicalAddress().ToString()),
                    IPv4 = string.Join(", ", v4),
                    Gateway = string.Join(", ", ip.GatewayAddresses.Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork).Select(g => g.Address.ToString())),
                    Dns = string.Join(", ", ip.DnsAddresses.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString())),
                    Speed = nic.Speed,
                });
            }
        }
        catch
        {
            // ignoreras
        }
        // Adaptern med gateway (den som används för internet) först.
        return list.OrderByDescending(a => a.Gateway.Length > 0).ToList();
    }

    // =====================================================================
    //  Batteri
    // =====================================================================

    private static BatteryData CollectBattery()
    {
        var b = new BatteryData();
        var bat = Wmi.First("SELECT Name, EstimatedChargeRemaining, BatteryStatus FROM Win32_Battery");
        if (bat is null) return b;

        b.Present = true;
        b.Name = Wmi.Str(bat, "Name");
        b.ChargePercent = Wmi.IntOrNull(bat, "EstimatedChargeRemaining");
        b.Status = Wmi.Int(bat, "BatteryStatus") switch
        {
            1 => "Laddar ur",
            2 => "Ansluten till ström",
            3 => "Fulladdat",
            4 => "Låg",
            5 => "Kritiskt låg",
            6 or 7 or 8 or 9 => "Laddar",
            11 => "Delvis laddat",
            _ => "",
        };

        var design = Wmi.First("SELECT DesignedCapacity FROM BatteryStaticData", Wmi.RootWmi);
        var full = Wmi.First("SELECT FullChargedCapacity FROM BatteryFullChargedCapacity", Wmi.RootWmi);
        var cycles = Wmi.First("SELECT CycleCount FROM BatteryCycleCount", Wmi.RootWmi);
        var dc = Wmi.Long(design, "DesignedCapacity");
        var fc = Wmi.Long(full, "FullChargedCapacity");
        if (dc > 0) b.DesignCapacity = dc;
        if (fc > 0) b.FullCapacity = fc;
        var cc = Wmi.IntOrNull(cycles, "CycleCount");
        if (cc is > 0) b.CycleCount = cc;
        return b;
    }

    // =====================================================================

    private static string Clean(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var lower = s.ToLowerInvariant();
        string[] junk = ["to be filled by o.e.m.", "default string", "system product name", "system manufacturer", "not applicable", "none", "o.e.m.", "oem"];
        return junk.Contains(lower) ? "" : s.Trim();
    }
}
