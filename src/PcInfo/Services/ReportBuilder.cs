using PcInfo.Infrastructure;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>Gör om rådata till sektioner med rubriker och rader – samma struktur används i programmet och i PDF/Word.</summary>
public static class ReportBuilder
{
    public static async Task<PcReport> CreateAsync(IProgress<string>? progress = null)
    {
        var raw = await SystemCollector.CollectAsync(progress);
        progress?.Report(L.T("Analyserar…", "Analyzing…"));
        return Build(raw);
    }

    public static PcReport Build(RawData raw)
    {
        var findings = Analyzer.Analyze(raw);
        return new PcReport
        {
            Raw = raw,
            Findings = findings,
            Score = Analyzer.Score(findings),
            Summary = BuildSummary(raw),
            Sections = BuildSections(raw),
        };
    }

    // ---------------------------------------------------------------------

    private static List<SummaryItem> BuildSummary(RawData r)
    {
        var m = r.Machine;
        var list = new List<SummaryItem>
        {
            new("system", L.T("Dator", "Computer"), Join(" ", m.Manufacturer, m.Model).OrDash(), Join(" · ", m.ChassisType, m.ComputerName)),
            new("system", "Windows", m.OsName.OrDash(), Join(" · ", m.OsDisplayVersion, m.BuildNumber > 0 ? $"build {m.BuildNumber}.{m.Ubr}" : "")),
            new("cpu", "Processor", r.Cpu.Name.OrDash(), r.Cpu.Cores > 0 ? L.T($"{r.Cpu.Cores} kärnor · {r.Cpu.Threads} trådar · {Format.Mhz(r.Cpu.MaxMhz)}", $"{r.Cpu.Cores} cores · {r.Cpu.Threads} threads · {Format.Mhz(r.Cpu.MaxMhz)}") : ""),
        };

        var gpu = r.Gpus.FirstOrDefault(g => !g.IsVirtual) ?? r.Gpus.FirstOrDefault();
        list.Add(new("gpu", L.T("Grafik", "Graphics"), gpu?.Name.OrDash() ?? "–",
            gpu is null ? "" : Join(" · ", gpu.MemoryBytes > 0 ? Format.Bytes(gpu.MemoryBytes) : "", gpu.Width > 0 ? $"{gpu.Width}×{gpu.Height}" : "")));

        var mods = r.Memory.Modules.Where(x => x.Capacity > 0).ToList();
        var memType = mods.Select(x => x.Type).FirstOrDefault(t => t.Length > 0) ?? "";
        var memSpeed = mods.Select(x => x.ConfiguredSpeed > 0 ? x.ConfiguredSpeed : x.Speed).DefaultIfEmpty(0).Max();
        list.Add(new("ram", L.T("Minne", "Memory"), Format.Bytes(r.Memory.Installed),
            Join(" · ", memType, memSpeed > 0 ? $"{memSpeed} MT/s" : "", L.T($"{Format.Percent(r.Memory.UsedPercent)} används", $"{Format.Percent(r.Memory.UsedPercent)} used"))));

        var total = r.Disks.Sum(d => d.Size);
        var sys = r.Disks.FirstOrDefault(d => d.IsSystemDisk);
        var sysVol = r.Volumes.FirstOrDefault(v => v.IsSystem);
        list.Add(new("storage", L.T("Lagring", "Storage"), total > 0 ? L.T($"{Format.DiskSize(total)} totalt", $"{Format.DiskSize(total)} total") : "–",
            Join(" · ", sys is null ? "" : $"System: {sys.MediaType.OrDash()}", sysVol is null ? "" : L.T($"{Format.Bytes(sysVol.Free)} ledigt på {sysVol.Letter}", $"{Format.Bytes(sysVol.Free)} free on {sysVol.Letter}"))));
        return list;
    }

    // ---------------------------------------------------------------------

    private static List<InfoSection> BuildSections(RawData r)
    {
        var list = new List<InfoSection>
        {
            SystemSection(r),
            CpuSection(r),
            GpuSection(r),
            MemorySection(r),
            StorageSection(r),
            SecuritySection(r),
            NetworkSection(r),
        };
        if (r.Battery.Present) list.Add(BatterySection(r));
        return list;
    }

    private static InfoSection SystemSection(RawData r)
    {
        var m = r.Machine;
        var s = new InfoSection("system", L.T("Dator & Windows", "Computer & Windows"), L.T("Datorn, operativsystemet, moderkortet och firmware.", "The computer, operating system, motherboard and firmware."), "");

        s.Groups.Add(new InfoGroup(L.T("Dator", "Computer"))
            .Add(L.T("Datornamn", "Computer name"), m.ComputerName)
            .Add(L.T("Tillverkare", "Manufacturer"), m.Manufacturer)
            .Add(L.T("Modell", "Model"), m.Model)
            .Add(L.T("Typ", "Type"), m.ChassisType)
            .Add(L.T("Inloggad användare", "Signed-in user"), m.UserName)
            .Add(L.T("Domän / arbetsgrupp", "Domain / workgroup"), m.Domain));

        var support = Analyzer.WindowsSupport(m);
        var lastUpdateMark = m.LastUpdate is { } lu ? (DateTime.Now - lu).TotalDays > 90 ? Severity.Critical : (DateTime.Now - lu).TotalDays > 45 ? Severity.Warning : (Severity?)null : null;
        s.Groups.Add(new InfoGroup("Windows")
            .Add(L.T("Utgåva", "Edition"), m.OsName)
            .Add("Version", m.OsDisplayVersion, support.Status switch
            {
                Analyzer.SupportStatus.Ended => Severity.Critical,
                Analyzer.SupportStatus.EndingSoon => Severity.Warning,
                Analyzer.SupportStatus.Supported => Severity.Good,
                _ => null,
            })
            .Add(L.T("Säkerhetsuppdateringar", "Security updates"), support.End is { } end
                ? support.Status == Analyzer.SupportStatus.Ended ? L.T($"Upphörde {Format.Date(end)}", $"Ended {Format.Date(end)}") : L.T($"Till {Format.Date(end)}", $"Until {Format.Date(end)}")
                : "")
            .Add("Build", m.BuildNumber > 0 ? $"{m.BuildNumber}.{m.Ubr}" : "")
            .Add(L.T("Arkitektur", "Architecture"), m.OsArchitecture)
            .Add(L.T("Språk", "Language"), m.OsLanguage)
            .Add(L.T("Aktivering", "Activation"), m.Activated is null ? "" : m.Activated.Value ? L.T("Aktiverad", "Activated") : L.T("Inte aktiverad", "Not activated"), m.Activated == false ? Severity.Warning : null)
            .Add(L.T("Installerad", "Installed"), m.InstallDate is null ? "" : $"{Format.Date(m.InstallDate)} ({Format.Age(m.InstallDate)})")
            .Add(L.T("Senaste uppdatering", "Latest update"), m.LastUpdate is null ? "" : $"{Format.Date(m.LastUpdate)} ({Format.Age(m.LastUpdate)}){(m.LastUpdateId is { Length: > 0 } id ? $" – {id}" : "")}", lastUpdateMark)
            .Add(L.T("Omstart väntar", "Restart pending"), m.PendingReboot ? L.T("Ja – starta om datorn", "Yes – restart the computer") : L.T("Nej", "No"), m.PendingReboot ? Severity.Warning : null)
            .Add(L.T("Senast startad", "Last started"), Format.DateAndTime(m.LastBoot))
            .Add(L.T("Drifttid", "Uptime"), Format.Duration(m.Uptime), m.Uptime is { TotalDays: > 14 } ? Severity.Info : null)
            .Add(L.T("Energischema", "Power plan"), m.PowerPlan)
            .Add(L.T("Tidszon", "Time zone"), m.TimeZone));

        s.Groups.Add(new InfoGroup(L.T("Moderkort & firmware", "Motherboard & firmware"))
            .Add(L.T("Moderkort", "Motherboard"), Join(" ", m.BoardManufacturer, m.BoardProduct))
            .Add(L.T("BIOS/UEFI-tillverkare", "BIOS/UEFI vendor"), m.BiosVendor)
            .Add(L.T("BIOS/UEFI-version", "BIOS/UEFI version"), m.BiosVersion)
            .Add(L.T("Datum", "Date"), m.BiosDate is null ? "" : $"{Format.Date(m.BiosDate)} ({Format.Age(m.BiosDate)})")
            .Add(L.T("Startläge", "Boot mode"), m.FirmwareType, m.FirmwareType.StartsWith("BIOS") ? Severity.Warning : null)
            .Add("Secure Boot", Format.YesNo(m.SecureBoot, L.T("På", "On"), L.T("Av", "Off")), m.SecureBoot == false ? Severity.Warning : m.SecureBoot == true ? Severity.Good : null));

        var startup = new InfoGroup(L.T("Autostart", "Startup"), L.T($"{m.StartupItems.Count} program startar med Windows", $"{m.StartupItems.Count} programs start with Windows"));
        foreach (var item in m.StartupItems.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
            startup.Add("Program", item);
        if (m.StartupItems.Count == 0) startup.Add("Program", L.T("Inga", "None"));
        foreach (var item in m.RunOnceItems.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
            startup.Add(L.T("Körs en gång", "Runs once"), item);
        s.Groups.Add(startup);

        if (m.StartupTasks.Count > 0)
        {
            var tasks = new InfoGroup(L.T("Schemalagda uppgifter vid start", "Scheduled tasks at startup"),
                L.T($"{m.StartupTasks.Count} uppgifter startar vid inloggning eller uppstart (syns i Schemaläggaren, inte i Aktivitetshanteraren)", $"{m.StartupTasks.Count} tasks start at sign-in or startup (shown in Task Scheduler, not in Task Manager)"));
            foreach (var t in m.StartupTasks.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
                tasks.Add(L.T("Uppgift", "Task"), t);
            s.Groups.Add(tasks);
        }

        // Stabilitet
        var st = r.Stability;
        var stab = new InfoGroup(L.T("Stabilitet", "Stability"), L.T($"senaste {StabilityData.Days} dagarna", $"last {StabilityData.Days} days"))
            .Add(L.T("Blåskärmar", "Blue screens"), st.BlueScreens is null ? L.T("Kunde inte läsas", "Could not be read")
                    : st.BlueScreens == 0 ? L.T("Inga", "None") : L.T($"{st.BlueScreens} (senast {Format.DateAndTime(st.LastBlueScreen)})", $"{st.BlueScreens} (latest {Format.DateAndTime(st.LastBlueScreen)})"),
                st.BlueScreens is >= 3 ? Severity.Critical : st.BlueScreens is >= 1 ? Severity.Warning : st.BlueScreens == 0 ? Severity.Good : null)
            .Add(L.T("Oväntade avstängningar", "Unexpected shutdowns"), st.UnexpectedShutdowns is null ? L.T("Kunde inte läsas", "Could not be read")
                    : st.UnexpectedShutdowns == 0 ? L.T("Inga", "None") : L.T($"{st.UnexpectedShutdowns} (senast {Format.DateAndTime(st.LastUnexpectedShutdown)})", $"{st.UnexpectedShutdowns} (latest {Format.DateAndTime(st.LastUnexpectedShutdown)})"),
                st.UnexpectedShutdowns is >= 2 ? Severity.Info : null);
        var broken = st.ProblemDevices.Count(d => !d.IsDisabledByUser);
        stab.Add(L.T("Enheter med problem", "Devices with problems"), broken == 0 ? L.T("Inga", "None") : broken.ToString(), broken > 0 ? Severity.Warning : Severity.Good);
        s.Groups.Add(stab);

        if (st.ProblemDevices.Count > 0)
        {
            var dev = new InfoGroup(L.T("Enheter med problem", "Devices with problems"), L.T("samma som gul triangel i Enhetshanteraren", "same as the yellow triangle in Device Manager"));
            foreach (var d in st.ProblemDevices.OrderBy(d => d.IsDisabledByUser).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase))
                dev.Add(d.Name, d.Problem, d.IsDisabledByUser ? null : Severity.Warning);
            s.Groups.Add(dev);
        }
        return s;
    }

    private static InfoSection CpuSection(RawData r)
    {
        var c = r.Cpu;
        var s = new InfoSection("cpu", "Processor", L.T("Processorns modell, kärnor, klockfrekvens och cache.", "Processor model, cores, clock speed and cache."), "");
        var g = new InfoGroup(c.Name.OrDash(), c.Manufacturer)
            .Add(L.T("Tillverkare", "Manufacturer"), c.Manufacturer)
            .Add(L.T("Sockel", "Socket"), c.Socket)
            .Add(L.T("Arkitektur", "Architecture"), c.Architecture)
            .Add(L.T("Antal processorer", "Number of processors"), c.Sockets > 1 ? c.Sockets.ToString() : "")
            .Add(L.T("Kärnor", "Cores"), c.Cores > 0 ? c.Cores.ToString() : "", c.Cores is > 0 and <= 2 ? Severity.Warning : null)
            .Add(L.T("Logiska processorer (trådar)", "Logical processors (threads)"), c.Threads > 0 ? c.Threads.ToString() : "")
            .Add(L.T("Basfrekvens", "Base speed"), Format.Mhz(c.MaxMhz))
            .Add(L.T("Aktuell frekvens", "Current speed"), Format.Mhz(c.CurrentMhz))
            .Add(L.T("L2-cache", "L2 cache"), c.L2Kb > 0 ? Format.Bytes(c.L2Kb * 1024) : "")
            .Add(L.T("L3-cache", "L3 cache"), c.L3Kb > 0 ? Format.Bytes(c.L3Kb * 1024) : "")
            .Add(L.T("Virtualisering", "Virtualization"), Format.YesNo(c.VirtualizationEnabled, L.T("Aktiverad", "Enabled"), L.T("Avstängd", "Disabled")), c.VirtualizationEnabled == false ? Severity.Info : null);
        if (c.LoadPercent is { } load)
        {
            g.Usage = load;
            g.UsageText = L.T($"Belastning {load} % (mätt under 1 s)", $"Load {load}% (measured for 1 s)");
        }
        s.Groups.Add(g);
        return s;
    }

    private static InfoSection GpuSection(RawData r)
    {
        var s = new InfoSection("gpu", L.T("Grafik", "Graphics"), L.T("Grafikkort, drivrutiner och skärmar.", "Graphics cards, drivers and displays."), "");
        foreach (var gpu in r.Gpus)
        {
            var g = new InfoGroup(gpu.Name, gpu.IsVirtual ? L.T("Virtuell skärmadapter", "Virtual display adapter") : gpu.Vendor)
                .Add(L.T("Tillverkare", "Manufacturer"), gpu.Vendor)
                .Add(L.T("Grafikprocessor", "Graphics processor"), gpu.Processor)
                .Add(L.T("Grafikminne", "Graphics memory"), gpu.MemoryBytes > 0 ? Format.Bytes(gpu.MemoryBytes) : "")
                .Add(L.T("Drivrutin", "Driver"), gpu.IsBasicDriver ? L.T("Saknas – Windows grunddrivrutin används", "Missing – using the basic Windows driver") : gpu.DriverVersion, gpu.IsBasicDriver ? Severity.Critical : null)
                .Add(L.T("Drivrutinsdatum", "Driver date"), gpu.DriverDate is null ? "" : $"{Format.Date(gpu.DriverDate)} ({Format.Age(gpu.DriverDate)})",
                    gpu.DriverDate is { } dd && (DateTime.Now - dd).TotalDays > 540 && !gpu.IsVirtual ? Severity.Info : null)
                .Add(L.T("Upplösning", "Resolution"), gpu.Width > 0 ? $"{gpu.Width} × {gpu.Height}" : "")
                .Add(L.T("Uppdateringsfrekvens", "Refresh rate"), gpu.RefreshRate > 1 ? $"{gpu.RefreshRate} Hz" : "")
                .Add("Status", gpu.Status == "OK" ? "OK" : gpu.Status, gpu.Status is not ("OK" or "") ? Severity.Warning : null);
            s.Groups.Add(g);
        }
        if (r.Gpus.Count == 0) s.Groups.Add(new InfoGroup(L.T("Inga grafikkort hittades", "No graphics cards found")));

        if (r.Monitors.Count > 0)
        {
            var mg = new InfoGroup(L.T("Skärmar", "Displays"), L.T($"{r.Monitors.Count} ansluten{(r.Monitors.Count > 1 ? "a" : "")}", $"{r.Monitors.Count} connected"));
            int i = 1;
            foreach (var mon in r.Monitors)
                mg.Add(L.T($"Skärm {i++}", $"Display {i++}"), Join(" · ", mon.Name, mon.Manufacturer != mon.Name ? mon.Manufacturer : "", mon.Year is { } y ? L.T($"tillverkad {y}", $"made in {y}") : ""));
            s.Groups.Add(mg);
        }
        return s;
    }

    private static InfoSection MemorySection(RawData r)
    {
        var mem = r.Memory;
        var s = new InfoSection("ram", L.T("Minne", "Memory"), L.T("Arbetsminne (RAM): storlek, användning och moduler.", "Memory (RAM): size, usage and modules."), "");
        var mods = mem.Modules.Where(x => x.Capacity > 0).ToList();

        var overview = new InfoGroup(L.T("Översikt", "Overview"))
            .Add(L.T("Installerat", "Installed"), Format.Bytes(mem.Installed), mem.Installed > 0 && mem.Installed < 7.5 * 1024 * 1024 * 1024 ? Severity.Critical : null)
            .Add(L.T("Användbart", "Usable"), Format.Bytes(mem.Total))
            .Add(L.T("Används", "In use"), Format.Bytes(mem.Total - mem.Available))
            .Add(L.T("Tillgängligt", "Available"), Format.Bytes(mem.Available))
            .Add(L.T("Allokerat (inkl. växlingsfil)", "Committed (incl. page file)"), mem.CommitLimit > 0 ? L.T($"{Format.Bytes(mem.CommitTotal)} av {Format.Bytes(mem.CommitLimit)}", $"{Format.Bytes(mem.CommitTotal)} of {Format.Bytes(mem.CommitLimit)}") : "")
            .Add(L.T("Minnesplatser", "Memory slots"), mem.Slots > 0 ? L.T($"{mods.Count} av {mem.Slots} används", $"{mods.Count} of {mem.Slots} used") : mods.Count > 0 ? L.T($"{mods.Count} moduler", $"{mods.Count} modules") : "")
            .Add(L.T("Max som stöds", "Maximum supported"), mem.MaxCapacity > 0 ? Format.Bytes(mem.MaxCapacity) : "")
            .Add(L.T("Kanaler", "Channels"), mods.Count == 1 && !mods[0].Type.StartsWith("LPDDR") && !mods[0].Soldered ? L.T("Troligen enkelkanal (en modul)", "Probably single channel (one module)") : mods.Count >= 2 ? L.T("Troligen dubbelkanal", "Probably dual channel") : "",
                mods.Count == 1 && !mods[0].Type.StartsWith("LPDDR") && !mods[0].Soldered ? Severity.Warning : null);
        if (mem.Total > 0)
        {
            overview.Usage = mem.UsedPercent;
            overview.UsageText = L.T($"{Format.Percent(mem.UsedPercent)} används", $"{Format.Percent(mem.UsedPercent)} used");
        }
        s.Groups.Add(overview);

        foreach (var mod in mods)
        {
            s.Groups.Add(new InfoGroup($"{Format.Bytes(mod.Capacity)} {mod.Type}".Trim(), mod.Slot)
                .Add(L.T("Plats", "Slot"), mod.Slot)
                .Add(L.T("Tillverkare", "Manufacturer"), mod.Manufacturer)
                .Add(L.T("Artikelnummer", "Part number"), mod.PartNumber)
                .Add(L.T("Typ", "Type"), Join(" ", mod.Type, mod.FormFactor))
                .Add(L.T("Märkhastighet", "Rated speed"), mod.Speed > 0 ? $"{mod.Speed} MT/s" : "")
                .Add(L.T("Körs i", "Running at"), mod.ConfiguredSpeed > 0 ? $"{mod.ConfiguredSpeed} MT/s" : "",
                    mod.Speed > 0 && mod.ConfiguredSpeed > 0 && mod.ConfiguredSpeed < mod.Speed * 0.9 ? Severity.Info : null));
        }
        return s;
    }

    private static InfoSection StorageSection(RawData r)
    {
        var s = new InfoSection("storage", L.T("Lagring", "Storage"), L.T("Fysiska diskar, hälsa och ledigt utrymme på enheterna.", "Physical disks, health and free space on your drives."), "");
        foreach (var d in r.Disks)
        {
            s.Groups.Add(new InfoGroup(d.Name.OrDash(), d.IsSystemDisk ? L.T("Systemdisk (Windows)", "System disk (Windows)") : $"Disk {d.Number}")
                .Add(L.T("Typ", "Type"), d.MediaType, d.IsSystemDisk && d.IsHdd ? Severity.Critical : null)
                .Add(L.T("Anslutning", "Connection"), d.BusType)
                .Add(L.T("Storlek", "Size"), Format.DiskSize(d.Size))
                .Add(L.T("Hälsa", "Health"), d.Health, !d.HealthKnown ? null : d.IsHealthy ? Severity.Good : d.HealthWarning ? Severity.Warning : Severity.Critical)
                .Add(L.T("Temperatur", "Temperature"), d.TemperatureC is { } t ? $"{t} °C" : "", d.TemperatureC is >= 70 ? Severity.Warning : null)
                .Add(L.T("Slitage", "Wear"), d.WearPercent is { } w ? $"{w} %" : "", d.WearPercent is >= 80 ? Severity.Warning : null)
                .Add(L.T("Drifttimmar", "Power-on hours"), d.PowerOnHours is { } h ? $"{h:N0} h".Replace(",", " ") : "")
                .Add("Firmware", d.Firmware));
        }

        foreach (var v in r.Volumes)
        {
            var title = $"{v.Letter} {(v.Label.Length > 0 ? v.Label : v.DriveType)}";
            var mark = v.FreePercent < 5 ? Severity.Critical : v.FreePercent < 15 ? Severity.Warning : (Severity?)null;
            s.Groups.Add(new InfoGroup(title, v.IsSystem ? L.T("Enhet · Windows", "Drive · Windows") : L.T("Enhet", "Drive"))
                {
                    Usage = v.UsedPercent,
                    UsageText = L.T($"{Format.Bytes(v.Free)} ledigt av {Format.Bytes(v.Total)}", $"{Format.Bytes(v.Free)} free of {Format.Bytes(v.Total)}"),
                }
                .Add(L.T("Ledigt", "Free"), $"{Format.Bytes(v.Free)} ({Format.Percent(v.FreePercent)})", mark)
                .Add(L.T("Använt", "Used"), Format.Bytes(v.Total - v.Free))
                .Add(L.T("Storlek", "Size"), Format.Bytes(v.Total))
                .Add(L.T("Filsystem", "File system"), v.FileSystem)
                .Add(L.T("Typ", "Type"), v.DriveType));
        }
        return s;
    }

    private static InfoSection SecuritySection(RawData r)
    {
        var sec = r.Security;
        var s = new InfoSection("security", L.T("Säkerhet", "Security"), L.T("Virusskydd, brandvägg, kryptering och skydd i firmware.", "Antivirus, firewall, encryption and firmware protection."), "");

        var av = new InfoGroup(L.T("Virusskydd", "Antivirus"));
        foreach (var a in sec.Antivirus)
            av.Add(a.Name, a.Enabled ? (a.UpToDate ? L.T("Aktivt · uppdaterat", "Active · up to date") : L.T("Aktivt · inaktuellt", "Active · out of date")) : L.T("Avstängt", "Off"),
                a.Enabled ? (a.UpToDate ? Severity.Good : Severity.Warning) : null);
        if (sec.DefenderEnabled is not null)
        {
            av.Add(L.T("Defender realtidsskydd", "Defender real-time protection"), Format.YesNo(sec.DefenderRealtime, L.T("På", "On"), L.T("Av", "Off")), sec.DefenderRealtime == true ? Severity.Good : null);
            av.Add(L.T("Definitioner", "Definitions"), sec.SignatureAgeDays is { } sa ? sa == 0 ? L.T("Uppdaterade idag", "Updated today") : L.T($"{sa} dagar gamla", $"{sa} days old") : "", sec.SignatureAgeDays is > 7 ? Severity.Warning : null);
            av.Add(L.T("Senaste snabbsökning", "Latest quick scan"), sec.QuickScanAgeDays is { } q ? q == 0 ? L.T("Idag", "Today") : L.T($"{q} dagar sedan", $"{q} days ago") : "");
        }
        if (av.Rows.Count == 0) av.Add("Status", L.T("Kunde inte läsas", "Could not be read"));
        s.Groups.Add(av);

        var fw = new InfoGroup(L.T("Brandvägg", "Firewall"))
            .Add(L.T("Privat nätverk", "Private network"), Format.YesNo(sec.FirewallPrivate, L.T("På", "On"), L.T("Av", "Off")), sec.FirewallPrivate == false ? Severity.Warning : sec.FirewallPrivate == true ? Severity.Good : null)
            .Add(L.T("Offentligt nätverk", "Public network"), Format.YesNo(sec.FirewallPublic, L.T("På", "On"), L.T("Av", "Off")), sec.FirewallPublic == false ? Severity.Warning : sec.FirewallPublic == true ? Severity.Good : null)
            .Add(L.T("Domännätverk", "Domain network"), Format.YesNo(sec.FirewallDomain, L.T("På", "On"), L.T("Av", "Off")));
        foreach (var p in sec.FirewallProducts) fw.Add(L.T("Brandväggsprogram", "Firewall program"), p);
        s.Groups.Add(fw);

        var m = r.Machine;
        s.Groups.Add(new InfoGroup("System")
            .Add(L.T("Användarkontokontroll (UAC)", "User Account Control (UAC)"), Format.YesNo(sec.Uac, L.T("På", "On"), L.T("Av", "Off")), sec.Uac == false ? Severity.Warning : sec.Uac == true ? Severity.Good : null)
            .Add("TPM", sec.TpmPresent is null ? L.T("Okänt", "Unknown") : sec.TpmPresent.Value ? L.T($"Ja{(sec.TpmVersion.Length > 0 ? $" – version {sec.TpmVersion}" : "")}", $"Yes{(sec.TpmVersion.Length > 0 ? $" – version {sec.TpmVersion}" : "")}") : L.T("Hittades inte", "Not found"),
                sec.TpmPresent == false ? Severity.Warning : sec.TpmVersion == "2.0" ? Severity.Good : null)
            .Add("Secure Boot", Format.YesNo(m.SecureBoot, L.T("På", "On"), L.T("Av", "Off")), m.SecureBoot == false ? Severity.Warning : m.SecureBoot == true ? Severity.Good : null)
            .Add(L.T("BitLocker (systemenhet)", "BitLocker (system drive)"), sec.BitLocker.Length > 0 ? sec.BitLocker : L.T("Okänt", "Unknown"), sec.BitLockerOn == true ? Severity.Good : null)
            .Add(L.T("Minnesintegritet (Kärnisolering)", "Memory integrity (Core isolation)"), Format.YesNo(sec.MemoryIntegrity, L.T("På", "On"), L.T("Av", "Off")), sec.MemoryIntegrity == true ? Severity.Good : null)
            .Add(L.T("Körs som administratör", "Running as administrator"), sec.IsAdmin ? L.T("Ja", "Yes") : L.T("Nej", "No")));
        return s;
    }

    private static InfoSection NetworkSection(RawData r)
    {
        var s = new InfoSection("network", L.T("Nätverk", "Network"), L.T("Aktiva nätverkskort och adresser.", "Active network adapters and addresses."), "");
        foreach (var n in r.Network)
        {
            s.Groups.Add(new InfoGroup(n.Name, n.Gateway.Length > 0 ? L.T($"{n.Type} · används för internet", $"{n.Type} · used for internet") : n.Type)
                .Add(L.T("Beskrivning", "Description"), n.Description)
                .Add(L.T("Länkhastighet", "Link speed"), Format.LinkSpeed(n.Speed), !n.IsWireless && n.Speed is > 0 and <= 100_000_000 && n.Gateway.Length > 0 ? Severity.Info : null)
                .Add(L.T("IPv4-adress", "IPv4 address"), n.IPv4)
                .Add("Gateway", n.Gateway)
                .Add("DNS", n.Dns)
                .Add(L.T("MAC-adress", "MAC address"), n.Mac));
        }
        if (r.Network.Count == 0) s.Groups.Add(new InfoGroup(L.T("Inga aktiva nätverkskort", "No active network adapters")));
        return s;
    }

    private static InfoSection BatterySection(RawData r)
    {
        var b = r.Battery;
        var s = new InfoSection("battery", L.T("Batteri", "Battery"), L.T("Laddning och batteriets hälsa.", "Charge level and battery health."), "");
        var g = new InfoGroup(b.Name.Length > 0 ? b.Name : L.T("Batteri", "Battery"))
            .Add(L.T("Laddning", "Charge"), b.ChargePercent is { } c ? $"{c} %" : "")
            .Add("Status", b.Status)
            .Add(L.T("Hälsa", "Health"), b.HealthPercent is { } h ? Format.Percent(h) + L.T(" av ursprunglig kapacitet", " of original capacity") : "",
                b.HealthPercent is < 60 ? Severity.Warning : b.HealthPercent is < 80 ? Severity.Info : b.HealthPercent is not null ? Severity.Good : null)
            .Add(L.T("Ursprunglig kapacitet", "Original capacity"), b.DesignCapacity is { } d ? $"{d:N0} mWh".Replace(",", " ") : "")
            .Add(L.T("Full laddning nu", "Full charge now"), b.FullCapacity is { } f ? $"{f:N0} mWh".Replace(",", " ") : "")
            .Add(L.T("Laddcykler", "Charge cycles"), b.CycleCount?.ToString());
        if (b.ChargePercent is { } cp)
        {
            g.Usage = cp;
            g.UsageText = L.T($"Laddat till {cp} %", $"Charged to {cp}%");
        }
        s.Groups.Add(g);
        return s;
    }

    // ---------------------------------------------------------------------

    private static string Join(string sep, params string[] parts) =>
        string.Join(sep, parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private static string OrDash(this string s) => string.IsNullOrWhiteSpace(s) ? "–" : s;
}
