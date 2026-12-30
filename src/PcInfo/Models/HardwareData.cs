namespace PcInfo.Models;

// Rådata som samlas in från Windows. Används både av analysen och för att bygga rapportens sektioner.

public sealed class MachineData
{
    public string ComputerName { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Domain { get; set; } = "";
    /// <summary>Datorn är med i en domän (annars visar <see cref="Domain"/> arbetsgruppen).</summary>
    public bool PartOfDomain { get; set; }
    public string Manufacturer { get; set; } = "";
    public string Model { get; set; } = "";
    public string ChassisType { get; set; } = "";
    public bool IsLaptop { get; set; }

    public string OsName { get; set; } = "";
    public string OsDisplayVersion { get; set; } = "";
    public string OsEdition { get; set; } = "";
    public string OsArchitecture { get; set; } = "";
    public int BuildNumber { get; set; }
    public int Ubr { get; set; }
    public string OsLanguage { get; set; } = "";
    public DateTime? InstallDate { get; set; }
    public DateTime? LastBoot { get; set; }
    public TimeSpan? Uptime { get; set; }
    public bool? Activated { get; set; }
    public DateTime? LastUpdate { get; set; }
    public string? LastUpdateId { get; set; }
    public bool PendingReboot { get; set; }
    public string TimeZone { get; set; } = "";

    public string PowerPlan { get; set; } = "";
    public bool PowerSaver { get; set; }

    public string BoardManufacturer { get; set; } = "";
    public string BoardProduct { get; set; } = "";
    public string BiosVendor { get; set; } = "";
    public string BiosVersion { get; set; } = "";
    public DateTime? BiosDate { get; set; }
    public string FirmwareType { get; set; } = "";
    public bool? SecureBoot { get; set; }

    /// <summary>Program som startar med Windows (Run-nycklar och Autostart-mappar) – samma som Aktivitetshanterarens lista.</summary>
    public List<string> StartupItems { get; } = [];

    /// <summary>Program som körs en gång vid nästa inloggning (RunOnce).</summary>
    public List<string> RunOnceItems { get; } = [];

    /// <summary>Schemalagda uppgifter (utanför Microsofts egna) som startar vid inloggning eller uppstart.</summary>
    public List<string> StartupTasks { get; } = [];

    /// <summary>Windows Server (har egen livscykel och ska inte bedömas som Windows 10/11).</summary>
    public bool IsServer =>
        OsEdition.StartsWith("Server", StringComparison.OrdinalIgnoreCase) || OsName.Contains("Server", StringComparison.OrdinalIgnoreCase);

    /// <summary>Windows 10 LTSC/LTSB (EnterpriseS, IoTEnterpriseS) – lång support, inga funktionsuppdateringar.</summary>
    public bool IsLtsc => OsEdition.Contains("EnterpriseS", StringComparison.OrdinalIgnoreCase);

    /// <summary>Enterprise- och Education-utgåvor har 36 månaders support per Windows 11-version (Home/Pro 24).</summary>
    public bool IsEnterpriseOrEducation =>
        OsEdition.Contains("Enterprise", StringComparison.OrdinalIgnoreCase) || OsEdition.Contains("Education", StringComparison.OrdinalIgnoreCase);

    public bool IsWindows11 => BuildNumber >= 22000 && !IsServer;
}

public sealed class CpuData
{
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Socket { get; set; } = "";
    public string Architecture { get; set; } = "";
    public int Sockets { get; set; } = 1;
    public int Cores { get; set; }
    public int Threads { get; set; }
    public int MaxMhz { get; set; }
    public int CurrentMhz { get; set; }
    public long L2Kb { get; set; }
    public long L3Kb { get; set; }
    /// <summary>Processorbelastning mätt under en sekund innan insamlingen började (PcInfo själv räknas inte).</summary>
    public int? LoadPercent { get; set; }
    public bool? VirtualizationEnabled { get; set; }
}

public sealed class GpuData
{
    public string Name { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string Processor { get; set; } = "";
    public string DriverVersion { get; set; } = "";
    public DateTime? DriverDate { get; set; }
    public long MemoryBytes { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int RefreshRate { get; set; }
    public string Status { get; set; } = "";
    public bool IsBasicDriver { get; set; }
    public bool IsVirtual { get; set; }
}

public sealed class MonitorData
{
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public int? Year { get; set; }
}

public sealed class MemoryModule
{
    public string Slot { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string PartNumber { get; set; } = "";
    public long Capacity { get; set; }
    public int Speed { get; set; }
    public int ConfiguredSpeed { get; set; }
    public string Type { get; set; } = "";
    public string FormFactor { get; set; } = "";
    /// <summary>Fastlött på moderkortet (kan inte bytas).</summary>
    public bool Soldered { get; set; }
}

public sealed class MemoryData
{
    public long Total { get; set; }
    public long Available { get; set; }
    public long CommitTotal { get; set; }
    public long CommitLimit { get; set; }
    public int Slots { get; set; }
    public long MaxCapacity { get; set; }
    public List<MemoryModule> Modules { get; } = [];

    public double UsedPercent => Total > 0 ? 100.0 * (Total - Available) / Total : 0;

    /// <summary>
    /// Installerat minne = summan av modulerna. <see cref="Total"/> är det Windows kan använda, som är
    /// lite mindre (en del reserveras för t.ex. integrerad grafik): 16 GB installerat visas ofta som 15,5 GB.
    /// Saknas moduluppgifter avrundas <see cref="Total"/> uppåt till hela GB.
    /// </summary>
    public long Installed
    {
        get
        {
            var sum = Modules.Where(m => m.Capacity > 0).Sum(m => m.Capacity);
            if (sum > 0) return sum;
            const long gb = 1024L * 1024 * 1024;
            return Total > 0 ? (long)Math.Ceiling((double)Total / gb) * gb : 0;
        }
    }
}

public sealed class DiskData
{
    public int Number { get; set; } = -1;
    public string Name { get; set; } = "";
    public string MediaType { get; set; } = "";
    public string BusType { get; set; } = "";
    public string Health { get; set; } = "";
    /// <summary>Falskt bara när Windows rapporterar Varning eller Ej frisk – okänd status räknas inte som fel.</summary>
    public bool IsHealthy { get; set; } = true;
    /// <summary>Windows rapporterar Varning (inte Ej frisk).</summary>
    public bool HealthWarning { get; set; }
    /// <summary>Hälsan är känd (Frisk, Varning eller Ej frisk).</summary>
    public bool HealthKnown { get; set; }
    public string Firmware { get; set; } = "";
    public long Size { get; set; }
    public bool IsSystemDisk { get; set; }
    public int? TemperatureC { get; set; }
    public int? WearPercent { get; set; }
    public long? PowerOnHours { get; set; }

    public bool IsHdd => MediaType == "HDD";
    public bool IsSsd => MediaType is "SSD" or "NVMe SSD";
}

public sealed class VolumeData
{
    public string Letter { get; set; } = "";
    public string Label { get; set; } = "";
    public string FileSystem { get; set; } = "";
    public string DriveType { get; set; } = "";
    /// <summary>Inbyggd disk (inte ett USB-minne eller liknande).</summary>
    public bool IsFixed { get; set; }
    public long Total { get; set; }
    public long Free { get; set; }
    public bool IsSystem { get; set; }

    public double UsedPercent => Total > 0 ? 100.0 * (Total - Free) / Total : 0;
    public double FreePercent => Total > 0 ? 100.0 * Free / Total : 0;
}

public sealed class AvProduct
{
    public string Name { get; set; } = "";
    public bool Enabled { get; set; }
    public bool UpToDate { get; set; }
}

public sealed class SecurityData
{
    public bool IsAdmin { get; set; }
    public List<AvProduct> Antivirus { get; } = [];
    public List<string> FirewallProducts { get; } = [];
    public bool? DefenderEnabled { get; set; }
    public bool? DefenderRealtime { get; set; }
    public int? SignatureAgeDays { get; set; }
    public int? QuickScanAgeDays { get; set; }
    public bool? FirewallDomain { get; set; }
    public bool? FirewallPrivate { get; set; }
    public bool? FirewallPublic { get; set; }
    public bool? Uac { get; set; }
    public bool? TpmPresent { get; set; }
    public string TpmVersion { get; set; } = "";
    public string BitLocker { get; set; } = "";
    public bool? BitLockerOn { get; set; }

    /// <summary>Minnesintegritet (HVCI, del av Kärnisolering) körs. Null = okänt.</summary>
    public bool? MemoryIntegrity { get; set; }
}

/// <summary>En enhet som Enhetshanteraren visar med gul triangel eller som inaktiverad.</summary>
public sealed class ProblemDevice
{
    public string Name { get; set; } = "";
    public string DeviceClass { get; set; } = "";
    public int Code { get; set; }
    public string Problem { get; set; } = "";

    /// <summary>Kod 22 = användaren har själv inaktiverat enheten – inget fel.</summary>
    public bool IsDisabledByUser => Code == 22;
}

/// <summary>Stabilitet: blåskärmar, oväntade avstängningar och enheter med problem.</summary>
public sealed class StabilityData
{
    public const int Days = 30;

    public List<ProblemDevice> ProblemDevices { get; } = [];

    /// <summary>Antal blåskärmar (BugCheck) senaste 30 dagarna. Null = loggen kunde inte läsas.</summary>
    public int? BlueScreens { get; set; }
    public DateTime? LastBlueScreen { get; set; }

    /// <summary>Antal oväntade avstängningar (Kernel-Power 41) senaste 30 dagarna – inkluderar blåskärmar.</summary>
    public int? UnexpectedShutdowns { get; set; }
    public DateTime? LastUnexpectedShutdown { get; set; }
}

public sealed class NetworkAdapterData
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "";
    public string Mac { get; set; } = "";
    public string IPv4 { get; set; } = "";
    public string Gateway { get; set; } = "";
    public string Dns { get; set; } = "";
    public long Speed { get; set; }
    public bool IsWireless { get; set; }
}

public sealed class BatteryData
{
    public bool Present { get; set; }
    public string Name { get; set; } = "";
    public int? ChargePercent { get; set; }
    public string Status { get; set; } = "";
    public long? DesignCapacity { get; set; }
    public long? FullCapacity { get; set; }
    public int? CycleCount { get; set; }

    public double? HealthPercent =>
        DesignCapacity is > 0 && FullCapacity is > 0 ? Math.Min(100, 100.0 * FullCapacity.Value / DesignCapacity.Value) : null;
}

/// <summary>Allt som samlats in vid ett tillfälle.</summary>
public sealed class RawData
{
    public DateTime Collected { get; set; } = DateTime.Now;
    public MachineData Machine { get; set; } = new();
    public CpuData Cpu { get; set; } = new();
    public List<GpuData> Gpus { get; set; } = [];
    public List<MonitorData> Monitors { get; set; } = [];
    public MemoryData Memory { get; set; } = new();
    public List<DiskData> Disks { get; set; } = [];
    public List<VolumeData> Volumes { get; set; } = [];
    public SecurityData Security { get; set; } = new();
    public List<NetworkAdapterData> Network { get; set; } = [];
    public BatteryData Battery { get; set; } = new();
    public StabilityData Stability { get; set; } = new();
}
