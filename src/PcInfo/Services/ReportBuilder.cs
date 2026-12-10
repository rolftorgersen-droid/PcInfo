using PcInfo.Infrastructure;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>Gör om rådata till sektioner med rubriker och rader – samma struktur används i programmet och i PDF/Word.</summary>
public static class ReportBuilder
{
    public static async Task<PcReport> CreateAsync(IProgress<string>? progress = null)
    {
        var raw = await SystemCollector.CollectAsync(progress);
        progress?.Report("Analyserar…");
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
            new("system", "Dator", Join(" ", m.Manufacturer, m.Model).OrDash(), Join(" · ", m.ChassisType, m.ComputerName)),
            new("system", "Windows", m.OsName.OrDash(), Join(" · ", m.OsDisplayVersion, m.BuildNumber > 0 ? $"build {m.BuildNumber}.{m.Ubr}" : "")),
            new("cpu", "Processor", r.Cpu.Name.OrDash(), r.Cpu.Cores > 0 ? $"{r.Cpu.Cores} kärnor · {r.Cpu.Threads} trådar · {Format.Mhz(r.Cpu.MaxMhz)}" : ""),
        };

        var gpu = r.Gpus.FirstOrDefault(g => !g.IsVirtual) ?? r.Gpus.FirstOrDefault();
        list.Add(new("gpu", "Grafik", gpu?.Name.OrDash() ?? "–",
            gpu is null ? "" : Join(" · ", gpu.MemoryBytes > 0 ? Format.Bytes(gpu.MemoryBytes) : "", gpu.Width > 0 ? $"{gpu.Width}×{gpu.Height}" : "")));

        var mods = r.Memory.Modules.Where(x => x.Capacity > 0).ToList();
        var memType = mods.Select(x => x.Type).FirstOrDefault(t => t.Length > 0) ?? "";
        var memSpeed = mods.Select(x => x.ConfiguredSpeed > 0 ? x.ConfiguredSpeed : x.Speed).DefaultIfEmpty(0).Max();
        list.Add(new("ram", "Minne", Format.Bytes(r.Memory.Installed),
            Join(" · ", memType, memSpeed > 0 ? $"{memSpeed} MT/s" : "", $"{Format.Percent(r.Memory.UsedPercent)} används")));

        var total = r.Disks.Sum(d => d.Size);
        var sys = r.Disks.FirstOrDefault(d => d.IsSystemDisk);
        var sysVol = r.Volumes.FirstOrDefault(v => v.IsSystem);
        list.Add(new("storage", "Lagring", total > 0 ? $"{Format.DiskSize(total)} totalt" : "–",
            Join(" · ", sys is null ? "" : $"System: {sys.MediaType.OrDash()}", sysVol is null ? "" : $"{Format.Bytes(sysVol.Free)} ledigt på {sysVol.Letter}")));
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
        var s = new InfoSection("system", "Dator & Windows", "Datorn, operativsystemet, moderkortet och firmware.", "");

        s.Groups.Add(new InfoGroup("Dator")
            .Add("Datornamn", m.ComputerName)
            .Add("Tillverkare", m.Manufacturer)
            .Add("Modell", m.Model)
            .Add("Typ", m.ChassisType)
            .Add("Inloggad användare", m.UserName)
            .Add("Domän / arbetsgrupp", m.Domain));

        var support = Analyzer.WindowsSupport(m);
        var lastUpdateMark = m.LastUpdate is { } lu ? (DateTime.Now - lu).TotalDays > 90 ? Severity.Critical : (DateTime.Now - lu).TotalDays > 45 ? Severity.Warning : (Severity?)null : null;
        s.Groups.Add(new InfoGroup("Windows")
            .Add("Utgåva", m.OsName)
            .Add("Version", m.OsDisplayVersion, support.Status switch
            {
                Analyzer.SupportStatus.Ended => Severity.Critical,
                Analyzer.SupportStatus.EndingSoon => Severity.Warning,
                Analyzer.SupportStatus.Supported => Severity.Good,
                _ => null,
            })
            .Add("Säkerhetsuppdateringar", support.End is { } end
                ? support.Status == Analyzer.SupportStatus.Ended ? $"Upphörde {Format.Date(end)}" : $"Till {Format.Date(end)}"
                : "")
            .Add("Build", m.BuildNumber > 0 ? $"{m.BuildNumber}.{m.Ubr}" : "")
            .Add("Arkitektur", m.OsArchitecture)
            .Add("Språk", m.OsLanguage)
            .Add("Aktivering", m.Activated is null ? "" : m.Activated.Value ? "Aktiverad" : "Inte aktiverad", m.Activated == false ? Severity.Warning : null)
            .Add("Installerad", m.InstallDate is null ? "" : $"{Format.Date(m.InstallDate)} ({Format.Age(m.InstallDate)})")
            .Add("Senaste uppdatering", m.LastUpdate is null ? "" : $"{Format.Date(m.LastUpdate)} ({Format.Age(m.LastUpdate)}){(m.LastUpdateId is { Length: > 0 } id ? $" – {id}" : "")}", lastUpdateMark)
            .Add("Omstart väntar", m.PendingReboot ? "Ja – starta om datorn" : "Nej", m.PendingReboot ? Severity.Warning : null)
            .Add("Senast startad", Format.DateAndTime(m.LastBoot))
            .Add("Drifttid", Format.Duration(m.Uptime), m.Uptime is { TotalDays: > 14 } ? Severity.Info : null)
            .Add("Energischema", m.PowerPlan)
            .Add("Tidszon", m.TimeZone));

        s.Groups.Add(new InfoGroup("Moderkort & firmware")
            .Add("Moderkort", Join(" ", m.BoardManufacturer, m.BoardProduct))
            .Add("BIOS/UEFI-tillverkare", m.BiosVendor)
            .Add("BIOS/UEFI-version", m.BiosVersion)
            .Add("Datum", m.BiosDate is null ? "" : $"{Format.Date(m.BiosDate)} ({Format.Age(m.BiosDate)})")
            .Add("Startläge", m.FirmwareType, m.FirmwareType.StartsWith("BIOS") ? Severity.Warning : null)
            .Add("Secure Boot", Format.YesNo(m.SecureBoot, "På", "Av"), m.SecureBoot == false ? Severity.Warning : m.SecureBoot == true ? Severity.Good : null));

        var startup = new InfoGroup("Autostart", $"{m.StartupItems.Count} program startar med Windows");
        foreach (var item in m.StartupItems.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
            startup.Add("Program", item);
        if (m.StartupItems.Count == 0) startup.Add("Program", "Inga");
        foreach (var item in m.RunOnceItems.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
            startup.Add("Körs en gång", item);
        s.Groups.Add(startup);

        if (m.StartupTasks.Count > 0)
        {
            var tasks = new InfoGroup("Schemalagda uppgifter vid start",
                $"{m.StartupTasks.Count} uppgifter startar vid inloggning eller uppstart (syns i Schemaläggaren, inte i Aktivitetshanteraren)");
            foreach (var t in m.StartupTasks.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
                tasks.Add("Uppgift", t);
            s.Groups.Add(tasks);
        }

        // Stabilitet
        var st = r.Stability;
        var stab = new InfoGroup("Stabilitet", $"senaste {StabilityData.Days} dagarna")
            .Add("Blåskärmar", st.BlueScreens is null ? "Kunde inte läsas"
                    : st.BlueScreens == 0 ? "Inga" : $"{st.BlueScreens} (senast {Format.DateAndTime(st.LastBlueScreen)})",
                st.BlueScreens is >= 3 ? Severity.Critical : st.BlueScreens is >= 1 ? Severity.Warning : st.BlueScreens == 0 ? Severity.Good : null)
            .Add("Oväntade avstängningar", st.UnexpectedShutdowns is null ? "Kunde inte läsas"
                    : st.UnexpectedShutdowns == 0 ? "Inga" : $"{st.UnexpectedShutdowns} (senast {Format.DateAndTime(st.LastUnexpectedShutdown)})",
                st.UnexpectedShutdowns is >= 2 ? Severity.Info : null);
        var broken = st.ProblemDevices.Count(d => !d.IsDisabledByUser);
        stab.Add("Enheter med problem", broken == 0 ? "Inga" : broken.ToString(), broken > 0 ? Severity.Warning : Severity.Good);
        s.Groups.Add(stab);

        if (st.ProblemDevices.Count > 0)
        {
            var dev = new InfoGroup("Enheter med problem", "samma som gul triangel i Enhetshanteraren");
            foreach (var d in st.ProblemDevices.OrderBy(d => d.IsDisabledByUser).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase))
                dev.Add(d.Name, d.Problem, d.IsDisabledByUser ? null : Severity.Warning);
            s.Groups.Add(dev);
        }
        return s;
    }

    private static InfoSection CpuSection(RawData r)
    {
        var c = r.Cpu;
        var s = new InfoSection("cpu", "Processor", "Processorns modell, kärnor, klockfrekvens och cache.", "");
        var g = new InfoGroup(c.Name.OrDash(), c.Manufacturer)
            .Add("Tillverkare", c.Manufacturer)
            .Add("Sockel", c.Socket)
            .Add("Arkitektur", c.Architecture)
            .Add("Antal processorer", c.Sockets > 1 ? c.Sockets.ToString() : "")
            .Add("Kärnor", c.Cores > 0 ? c.Cores.ToString() : "", c.Cores is > 0 and <= 2 ? Severity.Warning : null)
            .Add("Logiska processorer (trådar)", c.Threads > 0 ? c.Threads.ToString() : "")
            .Add("Basfrekvens", Format.Mhz(c.MaxMhz))
            .Add("Aktuell frekvens", Format.Mhz(c.CurrentMhz))
            .Add("L2-cache", c.L2Kb > 0 ? Format.Bytes(c.L2Kb * 1024) : "")
            .Add("L3-cache", c.L3Kb > 0 ? Format.Bytes(c.L3Kb * 1024) : "")
            .Add("Virtualisering", Format.YesNo(c.VirtualizationEnabled, "Aktiverad", "Avstängd"), c.VirtualizationEnabled == false ? Severity.Info : null);
        if (c.LoadPercent is { } load)
        {
            g.Usage = load;
            g.UsageText = $"Belastning {load} % (mätt under 1 s)";
        }
        s.Groups.Add(g);
        return s;
    }

    private static InfoSection GpuSection(RawData r)
    {
        var s = new InfoSection("gpu", "Grafik", "Grafikkort, drivrutiner och skärmar.", "");
        foreach (var gpu in r.Gpus)
        {
            var g = new InfoGroup(gpu.Name, gpu.IsVirtual ? "Virtuell skärmadapter" : gpu.Vendor)
                .Add("Tillverkare", gpu.Vendor)
                .Add("Grafikprocessor", gpu.Processor)
                .Add("Grafikminne", gpu.MemoryBytes > 0 ? Format.Bytes(gpu.MemoryBytes) : "")
                .Add("Drivrutin", gpu.IsBasicDriver ? "Saknas – Windows grunddrivrutin används" : gpu.DriverVersion, gpu.IsBasicDriver ? Severity.Critical : null)
                .Add("Drivrutinsdatum", gpu.DriverDate is null ? "" : $"{Format.Date(gpu.DriverDate)} ({Format.Age(gpu.DriverDate)})",
                    gpu.DriverDate is { } dd && (DateTime.Now - dd).TotalDays > 540 && !gpu.IsVirtual ? Severity.Info : null)
                .Add("Upplösning", gpu.Width > 0 ? $"{gpu.Width} × {gpu.Height}" : "")
                .Add("Uppdateringsfrekvens", gpu.RefreshRate > 1 ? $"{gpu.RefreshRate} Hz" : "")
                .Add("Status", gpu.Status == "OK" ? "OK" : gpu.Status, gpu.Status is not ("OK" or "") ? Severity.Warning : null);
            s.Groups.Add(g);
        }
        if (r.Gpus.Count == 0) s.Groups.Add(new InfoGroup("Inga grafikkort hittades"));

        if (r.Monitors.Count > 0)
        {
            var mg = new InfoGroup("Skärmar", $"{r.Monitors.Count} ansluten{(r.Monitors.Count > 1 ? "a" : "")}");
            int i = 1;
            foreach (var mon in r.Monitors)
                mg.Add($"Skärm {i++}", Join(" · ", mon.Name, mon.Manufacturer != mon.Name ? mon.Manufacturer : "", mon.Year is { } y ? $"tillverkad {y}" : ""));
            s.Groups.Add(mg);
        }
        return s;
    }

    private static InfoSection MemorySection(RawData r)
    {
        var mem = r.Memory;
        var s = new InfoSection("ram", "Minne", "Arbetsminne (RAM): storlek, användning och moduler.", "");
        var mods = mem.Modules.Where(x => x.Capacity > 0).ToList();

        var overview = new InfoGroup("Översikt")
            .Add("Installerat", Format.Bytes(mem.Installed), mem.Installed > 0 && mem.Installed < 7.5 * 1024 * 1024 * 1024 ? Severity.Critical : null)
            .Add("Användbart", Format.Bytes(mem.Total))
            .Add("Används", Format.Bytes(mem.Total - mem.Available))
            .Add("Tillgängligt", Format.Bytes(mem.Available))
            .Add("Allokerat (inkl. växlingsfil)", mem.CommitLimit > 0 ? $"{Format.Bytes(mem.CommitTotal)} av {Format.Bytes(mem.CommitLimit)}" : "")
            .Add("Minnesplatser", mem.Slots > 0 ? $"{mods.Count} av {mem.Slots} används" : mods.Count > 0 ? $"{mods.Count} moduler" : "")
            .Add("Max som stöds", mem.MaxCapacity > 0 ? Format.Bytes(mem.MaxCapacity) : "")
            .Add("Kanaler", mods.Count == 1 && !mods[0].Type.StartsWith("LPDDR") && mods[0].FormFactor != "Inlött" ? "Troligen enkelkanal (en modul)" : mods.Count >= 2 ? "Troligen dubbelkanal" : "",
                mods.Count == 1 && !mods[0].Type.StartsWith("LPDDR") && mods[0].FormFactor != "Inlött" ? Severity.Warning : null);
        if (mem.Total > 0)
        {
            overview.Usage = mem.UsedPercent;
            overview.UsageText = $"{Format.Percent(mem.UsedPercent)} används";
        }
        s.Groups.Add(overview);

        foreach (var mod in mods)
        {
            s.Groups.Add(new InfoGroup($"{Format.Bytes(mod.Capacity)} {mod.Type}".Trim(), mod.Slot)
                .Add("Plats", mod.Slot)
                .Add("Tillverkare", mod.Manufacturer)
                .Add("Artikelnummer", mod.PartNumber)
                .Add("Typ", Join(" ", mod.Type, mod.FormFactor))
                .Add("Märkhastighet", mod.Speed > 0 ? $"{mod.Speed} MT/s" : "")
                .Add("Körs i", mod.ConfiguredSpeed > 0 ? $"{mod.ConfiguredSpeed} MT/s" : "",
                    mod.Speed > 0 && mod.ConfiguredSpeed > 0 && mod.ConfiguredSpeed < mod.Speed * 0.9 ? Severity.Info : null));
        }
        return s;
    }

    private static InfoSection StorageSection(RawData r)
    {
        var s = new InfoSection("storage", "Lagring", "Fysiska diskar, hälsa och ledigt utrymme på enheterna.", "");
        foreach (var d in r.Disks)
        {
            s.Groups.Add(new InfoGroup(d.Name.OrDash(), d.IsSystemDisk ? "Systemdisk (Windows)" : $"Disk {d.Number}")
                .Add("Typ", d.MediaType, d.IsSystemDisk && d.IsHdd ? Severity.Critical : null)
                .Add("Anslutning", d.BusType)
                .Add("Storlek", Format.DiskSize(d.Size))
                .Add("Hälsa", d.Health, !d.HealthKnown ? null : d.IsHealthy ? Severity.Good : d.HealthWarning ? Severity.Warning : Severity.Critical)
                .Add("Temperatur", d.TemperatureC is { } t ? $"{t} °C" : "", d.TemperatureC is >= 70 ? Severity.Warning : null)
                .Add("Slitage", d.WearPercent is { } w ? $"{w} %" : "", d.WearPercent is >= 80 ? Severity.Warning : null)
                .Add("Drifttimmar", d.PowerOnHours is { } h ? $"{h:N0} h".Replace(",", " ") : "")
                .Add("Firmware", d.Firmware));
        }

        foreach (var v in r.Volumes)
        {
            var title = $"{v.Letter} {(v.Label.Length > 0 ? v.Label : v.DriveType)}";
            var mark = v.FreePercent < 5 ? Severity.Critical : v.FreePercent < 15 ? Severity.Warning : (Severity?)null;
            s.Groups.Add(new InfoGroup(title, v.IsSystem ? "Enhet · Windows" : "Enhet")
                {
                    Usage = v.UsedPercent,
                    UsageText = $"{Format.Bytes(v.Free)} ledigt av {Format.Bytes(v.Total)}",
                }
                .Add("Ledigt", $"{Format.Bytes(v.Free)} ({Format.Percent(v.FreePercent)})", mark)
                .Add("Använt", Format.Bytes(v.Total - v.Free))
                .Add("Storlek", Format.Bytes(v.Total))
                .Add("Filsystem", v.FileSystem)
                .Add("Typ", v.DriveType));
        }
        return s;
    }

    private static InfoSection SecuritySection(RawData r)
    {
        var sec = r.Security;
        var s = new InfoSection("security", "Säkerhet", "Virusskydd, brandvägg, kryptering och skydd i firmware.", "");

        var av = new InfoGroup("Virusskydd");
        foreach (var a in sec.Antivirus)
            av.Add(a.Name, a.Enabled ? (a.UpToDate ? "Aktivt · uppdaterat" : "Aktivt · inaktuellt") : "Avstängt",
                a.Enabled ? (a.UpToDate ? Severity.Good : Severity.Warning) : null);
        if (sec.DefenderEnabled is not null)
        {
            av.Add("Defender realtidsskydd", Format.YesNo(sec.DefenderRealtime, "På", "Av"), sec.DefenderRealtime == true ? Severity.Good : null);
            av.Add("Definitioner", sec.SignatureAgeDays is { } sa ? sa == 0 ? "Uppdaterade idag" : $"{sa} dagar gamla" : "", sec.SignatureAgeDays is > 7 ? Severity.Warning : null);
            av.Add("Senaste snabbsökning", sec.QuickScanAgeDays is { } q ? q == 0 ? "Idag" : $"{q} dagar sedan" : "");
        }
        if (av.Rows.Count == 0) av.Add("Status", "Kunde inte läsas");
        s.Groups.Add(av);

        var fw = new InfoGroup("Brandvägg")
            .Add("Privat nätverk", Format.YesNo(sec.FirewallPrivate, "På", "Av"), sec.FirewallPrivate == false ? Severity.Warning : sec.FirewallPrivate == true ? Severity.Good : null)
            .Add("Offentligt nätverk", Format.YesNo(sec.FirewallPublic, "På", "Av"), sec.FirewallPublic == false ? Severity.Warning : sec.FirewallPublic == true ? Severity.Good : null)
            .Add("Domännätverk", Format.YesNo(sec.FirewallDomain, "På", "Av"));
        foreach (var p in sec.FirewallProducts) fw.Add("Brandväggsprogram", p);
        s.Groups.Add(fw);

        var m = r.Machine;
        s.Groups.Add(new InfoGroup("System")
            .Add("Användarkontokontroll (UAC)", Format.YesNo(sec.Uac, "På", "Av"), sec.Uac == false ? Severity.Warning : sec.Uac == true ? Severity.Good : null)
            .Add("TPM", sec.TpmPresent is null ? "Okänt" : sec.TpmPresent.Value ? $"Ja{(sec.TpmVersion.Length > 0 ? $" – version {sec.TpmVersion}" : "")}" : "Hittades inte",
                sec.TpmPresent == false ? Severity.Warning : sec.TpmVersion == "2.0" ? Severity.Good : null)
            .Add("Secure Boot", Format.YesNo(m.SecureBoot, "På", "Av"), m.SecureBoot == false ? Severity.Warning : m.SecureBoot == true ? Severity.Good : null)
            .Add("BitLocker (systemenhet)", sec.BitLocker.Length > 0 ? sec.BitLocker : "Okänt", sec.BitLockerOn == true ? Severity.Good : null)
            .Add("Minnesintegritet (Kärnisolering)", Format.YesNo(sec.MemoryIntegrity, "På", "Av"), sec.MemoryIntegrity == true ? Severity.Good : null)
            .Add("Körs som administratör", sec.IsAdmin ? "Ja" : "Nej"));
        return s;
    }

    private static InfoSection NetworkSection(RawData r)
    {
        var s = new InfoSection("network", "Nätverk", "Aktiva nätverkskort och adresser.", "");
        foreach (var n in r.Network)
        {
            s.Groups.Add(new InfoGroup(n.Name, n.Gateway.Length > 0 ? $"{n.Type} · används för internet" : n.Type)
                .Add("Beskrivning", n.Description)
                .Add("Länkhastighet", Format.LinkSpeed(n.Speed), !n.IsWireless && n.Speed is > 0 and <= 100_000_000 && n.Gateway.Length > 0 ? Severity.Info : null)
                .Add("IPv4-adress", n.IPv4)
                .Add("Gateway", n.Gateway)
                .Add("DNS", n.Dns)
                .Add("MAC-adress", n.Mac));
        }
        if (r.Network.Count == 0) s.Groups.Add(new InfoGroup("Inga aktiva nätverkskort"));
        return s;
    }

    private static InfoSection BatterySection(RawData r)
    {
        var b = r.Battery;
        var s = new InfoSection("battery", "Batteri", "Laddning och batteriets hälsa.", "");
        var g = new InfoGroup(b.Name.Length > 0 ? b.Name : "Batteri")
            .Add("Laddning", b.ChargePercent is { } c ? $"{c} %" : "")
            .Add("Status", b.Status)
            .Add("Hälsa", b.HealthPercent is { } h ? Format.Percent(h) + " av ursprunglig kapacitet" : "",
                b.HealthPercent is < 60 ? Severity.Warning : b.HealthPercent is < 80 ? Severity.Info : b.HealthPercent is not null ? Severity.Good : null)
            .Add("Ursprunglig kapacitet", b.DesignCapacity is { } d ? $"{d:N0} mWh".Replace(",", " ") : "")
            .Add("Full laddning nu", b.FullCapacity is { } f ? $"{f:N0} mWh".Replace(",", " ") : "")
            .Add("Laddcykler", b.CycleCount?.ToString());
        if (b.ChargePercent is { } cp)
        {
            g.Usage = cp;
            g.UsageText = $"Laddat till {cp} %";
        }
        s.Groups.Add(g);
        return s;
    }

    // ---------------------------------------------------------------------

    private static string Join(string sep, params string[] parts) =>
        string.Join(sep, parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private static string OrDash(this string s) => string.IsNullOrWhiteSpace(s) ? "–" : s;
}
