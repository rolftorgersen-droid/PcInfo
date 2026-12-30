using PcInfo.Infrastructure;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>
/// Bedömer insamlad data och ger styrkor, svagheter och konkreta förbättringstips.
/// Reglerna är medvetet enkla och försiktiga – hellre ett tips för lite än ett felaktigt larm.
/// </summary>
public static class Analyzer
{
    private const double Gb = 1024d * 1024 * 1024;

    public static List<Finding> Analyze(RawData r)
    {
        var f = new List<Finding>();
        Windows(r, f);
        Cpu(r, f);
        Memory(r, f);
        Storage(r, f);
        Graphics(r, f);
        Security(r, f);
        Firmware(r, f);
        Battery(r, f);
        Network(r, f);
        Stability(r, f);

        return f.OrderByDescending(x => x.Severity == Severity.Good ? -1 : (int)x.Severity).ToList();
    }

    /// <summary>Hälsopoäng 0–100: utgår från 100 och dras av för varje problem.</summary>
    public static int Score(List<Finding> findings)
    {
        int score = 100;
        foreach (var x in findings)
        {
            score -= x.Severity switch
            {
                Severity.Critical => 15,
                Severity.Warning => 7,
                Severity.Info => 2,
                _ => 0,
            };
        }
        return Math.Clamp(score, 0, 100);
    }

    // ---------------------------------------------------------------------

    public enum SupportStatus { Unknown, Supported, EndingSoon, Ended }

    public readonly record struct WindowsSupportInfo(SupportStatus Status, DateTime? End);

    /// <summary>
    /// Sista dag med säkerhetsuppdateringar per build: (Home/Pro, Enterprise/Education).
    /// Källa: Microsofts livscykelsidor för Windows 10 och Windows 11. Fyll på när en ny version släpps.
    /// </summary>
    private static readonly (int Build, DateTime Home, DateTime Enterprise)[] Windows11Lifecycle =
    [
        (22000, new(2023, 10, 10), new(2024, 10, 8)),   // 21H2
        (22621, new(2024, 10, 8), new(2025, 10, 14)),   // 22H2
        (22631, new(2025, 11, 11), new(2026, 11, 10)),  // 23H2
        (26100, new(2026, 10, 13), new(2027, 10, 12)),  // 24H2
        (26200, new(2027, 10, 12), new(2028, 10, 10)),  // 25H2
    ];

    /// <summary>Senaste kända build. Nyare builds än så räknas som aktuella.</summary>
    private static int LatestKnownBuild => Windows11Lifecycle[^1].Build;

    /// <summary>Bedömer om Windows-versionen fortfarande får säkerhetsuppdateringar.</summary>
    public static WindowsSupportInfo WindowsSupport(MachineData m)
    {
        // Windows Server och LTSC har egna, långa livscykler – larma inte felaktigt.
        if (m.BuildNumber <= 0 || m.IsServer || m.IsLtsc) return new(SupportStatus.Unknown, null);

        DateTime? end = null;
        if (!m.IsWindows11)
            end = new DateTime(2025, 10, 14);
        else if (m.BuildNumber <= LatestKnownBuild)
        {
            var row = Windows11Lifecycle.LastOrDefault(x => x.Build <= m.BuildNumber);
            if (row.Build > 0) end = m.IsEnterpriseOrEducation ? row.Enterprise : row.Home;
        }
        if (end is null) return new(SupportStatus.Supported, null);

        var today = DateTime.Today;
        var status = today > end.Value ? SupportStatus.Ended
                   : (end.Value - today).TotalDays < 120 ? SupportStatus.EndingSoon
                   : SupportStatus.Supported;
        return new(status, end);
    }

    private static void Windows(RawData r, List<Finding> f)
    {
        var m = r.Machine;
        const string cat = "Windows";

        switch (WindowsSupport(m))
        {
            case { Status: SupportStatus.Ended } w when !m.IsWindows11:
                f.Add(new(Severity.Critical, cat, L.T("Windows 10 får inte längre säkerhetsuppdateringar", "Windows 10 no longer receives security updates"),
                    L.T($"Datorn kör {m.OsName} ({m.OsDisplayVersion}). Microsofts ordinarie support för Windows 10 upphörde {Format.Date(w.End)}.", $"This computer runs {m.OsName} ({m.OsDisplayVersion}). Microsoft's regular support for Windows 10 ended on {Format.Date(w.End)}."),
                    L.T("Uppgradera till Windows 11 (gratis om datorn uppfyller kraven), eller anslut till Extended Security Updates (ESU) som tillfällig lösning.", "Upgrade to Windows 11 (free if the computer meets the requirements), or enroll in Extended Security Updates (ESU) as a temporary solution.")));
                break;
            case { Status: SupportStatus.Ended } w:
                f.Add(new(Severity.Critical, cat, L.T("Windows 11-versionen får inte längre säkerhetsuppdateringar", "This Windows 11 version no longer receives security updates"),
                    L.T($"Version {m.OsDisplayVersion} (build {m.BuildNumber}) av {m.OsName} fick sin sista säkerhetsuppdatering {Format.Date(w.End)}.", $"Version {m.OsDisplayVersion} (build {m.BuildNumber}) of {m.OsName} received its last security update on {Format.Date(w.End)}."),
                    L.T("Öppna Inställningar › Windows Update och installera den senaste funktionsuppdateringen. Den är gratis och dina filer och program finns kvar.", "Open Settings › Windows Update and install the latest feature update. It is free, and your files and programs are kept.")));
                break;
            case { Status: SupportStatus.EndingSoon } w:
                f.Add(new(Severity.Warning, cat, L.T("Windows-versionen når snart slutet av sin support", "This Windows version is nearing the end of support"),
                    L.T($"Version {m.OsDisplayVersion} (build {m.BuildNumber}) får säkerhetsuppdateringar till {Format.Date(w.End)}.", $"Version {m.OsDisplayVersion} (build {m.BuildNumber}) receives security updates until {Format.Date(w.End)}."),
                    L.T("Installera den senaste funktionsuppdateringen via Inställningar › Windows Update innan dess.", "Install the latest feature update from Settings › Windows Update before then.")));
                break;
            case { Status: SupportStatus.Supported }:
                f.Add(new(Severity.Good, cat, L.T("Windows-versionen får säkerhetsuppdateringar", "This Windows version receives security updates"),
                    $"{m.OsName} {m.OsDisplayVersion} (build {m.BuildNumber}.{m.Ubr})."));
                break;
        }

        if (m.Activated == false)
            f.Add(new(Severity.Warning, cat, L.T("Windows är inte aktiverat", "Windows is not activated"),
                L.T("Ett oaktiverat Windows har begränsade anpassningsmöjligheter och visar påminnelser.", "Windows has limited personalization options and shows reminders until it is activated."),
                L.T("Gå till Inställningar › System › Aktivering och ange en giltig produktnyckel eller logga in med det Microsoft-konto som licensen är kopplad till.", "Go to Settings › System › Activation and enter a valid product key, or sign in with the Microsoft account your license is linked to.")));

        if (m.LastUpdate is { } lu)
        {
            var days = (DateTime.Now - lu).TotalDays;
            if (days > 90)
                f.Add(new(Severity.Critical, cat, L.T("Inga uppdateringar på länge", "No updates for a long time"),
                    L.T($"Senaste installerade uppdateringen ({m.LastUpdateId}) är från {Format.Date(lu)} – {Format.Age(lu)}.", $"The latest installed update ({m.LastUpdateId}) is from {Format.Date(lu)} – {Format.Age(lu)}."),
                    L.T("Kör Windows Update och kontrollera att uppdateringar inte är pausade.", "Run Windows Update and check that updates are not paused.")));
            else if (days > 45)
                f.Add(new(Severity.Warning, cat, L.T("Windows Update kan ligga efter", "Windows Update may be falling behind"),
                    L.T($"Senaste installerade uppdateringen är från {Format.Date(lu)} ({Format.Age(lu)}). Microsoft släpper säkerhetsuppdateringar varje månad.", $"The latest installed update is from {Format.Date(lu)} ({Format.Age(lu)}). Microsoft releases security updates every month."),
                    L.T("Öppna Inställningar › Windows Update och sök efter uppdateringar.", "Open Settings › Windows Update and check for updates.")));
        }

        if (m.PendingReboot)
            f.Add(new(Severity.Warning, cat, L.T("Omstart krävs", "Restart required"),
                L.T("Windows väntar på en omstart för att slutföra installationen av uppdateringar.", "Windows is waiting for a restart to finish installing updates."),
                L.T("Starta om datorn när det passar så att uppdateringarna börjar gälla.", "Restart the computer when it suits you so that the updates take effect.")));

        if (m.Uptime is { TotalDays: > 14 } up)
            f.Add(new(Severity.Info, cat, L.T("Datorn har inte startats om på länge", "The computer has not been restarted for a long time"),
                L.T($"Drifttid: {Format.Duration(up)}. Snabbstart gör att \"Stäng av\" inte nollställer systemet helt.", $"Uptime: {Format.Duration(up)}. Because of Fast Startup, \"Shut down\" does not fully reset the system."),
                L.T("Välj Starta om (inte Stäng av) ibland – det frigör minne och slutför uppdateringar.", "Choose Restart (not Shut down) now and then – it frees up memory and finishes updates.")));

        if (m.StartupItems.Count > 12)
            f.Add(new(Severity.Warning, cat, L.T("Många program startar automatiskt", "Many programs start automatically"),
                L.T($"{m.StartupItems.Count} program startar med Windows, vilket ger längre uppstart och mer minne i bakgrunden.", $"{m.StartupItems.Count} programs start with Windows, which makes startup slower and uses more memory in the background."),
                L.T("Öppna Aktivitetshanteraren › Autostartade appar och inaktivera det du inte behöver direkt vid start.", "Open Task Manager › Startup apps and disable anything you do not need right after startup.")));
        else if (m.StartupItems.Count > 7)
            f.Add(new(Severity.Info, cat, L.T("Flera program startar automatiskt", "Several programs start automatically"),
                L.T($"{m.StartupItems.Count} program startar med Windows.", $"{m.StartupItems.Count} programs start with Windows."),
                L.T("Se över listan i Aktivitetshanteraren › Autostartade appar och stäng av det som inte behövs.", "Review the list in Task Manager › Startup apps and turn off anything you do not need.")));

        if (m.PowerSaver && !m.IsLaptop)
            f.Add(new(Severity.Info, cat, L.T("Energisparläge på en stationär dator", "Power saver on a desktop computer"),
                L.T("Energischemat \"Energisparläge\" begränsar processorns prestanda.", "The \"Power saver\" power plan limits processor performance."),
                L.T("Välj Balanserat under Kontrollpanelen › Energialternativ om du vill ha full prestanda.", "Choose Balanced under Control Panel › Power Options if you want full performance.")));

        if (m.InstallDate is { } inst && (DateTime.Now - inst).TotalDays > 365 * 5)
            f.Add(new(Severity.Info, cat, L.T("Gammal Windows-installation", "Old Windows installation"),
                L.T($"Windows installerades {Format.Date(inst)}. Äldre installationer samlar ofta på sig program och inställningar som gör datorn långsammare.", $"Windows was installed on {Format.Date(inst)}. Older installations often collect programs and settings that slow the computer down."),
                L.T("Överväg Inställningar › System › Återställning › \"Återställ den här datorn\" (behåll filer) om datorn känns trög.", "If the computer feels slow, consider Settings › System › Recovery › \"Reset this PC\" (keep my files).")));
    }

    private static void Cpu(RawData r, List<Finding> f)
    {
        var c = r.Cpu;
        const string cat = "Processor";
        if (c.Cores == 0) return;

        if (c.Cores <= 2)
            f.Add(new(Severity.Warning, cat, L.T("Få processorkärnor", "Few processor cores"),
                L.T($"{c.Name} har {c.Cores} kärnor / {c.Threads} trådar. Moderna program och webbläsare drar nytta av fler kärnor.", $"{c.Name} has {c.Cores} cores / {c.Threads} threads. Modern programs and browsers benefit from more cores."),
                L.T("Begränsa antalet program som körs samtidigt. Vid nästa datorbyte: minst 6 kärnor rekommenderas.", "Limit the number of programs running at the same time. For your next computer, at least 6 cores are recommended.")));
        else if (c.Cores >= 8)
            f.Add(new(Severity.Good, cat, L.T("Kraftfull processor", "Powerful processor"), L.T($"{c.Cores} kärnor och {c.Threads} trådar.", $"{c.Cores} cores and {c.Threads} threads.")));

        if (c.LoadPercent is > 80)
            f.Add(new(Severity.Info, cat, L.T("Hög processorbelastning just nu", "High processor load right now"),
                L.T($"Processorn var belastad till {c.LoadPercent} % (mätt under en sekund innan insamlingen, PcInfo själv inte medräknat).", $"Processor load was {c.LoadPercent}% (measured for one second before the scan, not counting PcInfo itself)."),
                L.T("Kontrollera i Aktivitetshanteraren vilka program som använder mest processor.", "Check in Task Manager which programs use the most processor time.")));

        if (c.VirtualizationEnabled == false)
            f.Add(new(Severity.Info, cat, L.T("Virtualisering är avstängd i BIOS/UEFI", "Virtualization is disabled in BIOS/UEFI"),
                L.T("Krävs för t.ex. WSL, Windows-sandlåda, Hyper-V, Android-appar och vissa säkerhetsfunktioner (VBS).", "Required for e.g. WSL, Windows Sandbox, Hyper-V, Android apps and some security features (VBS)."),
                L.T("Aktivera Intel VT-x / AMD-V (SVM) i BIOS/UEFI om du behöver dessa funktioner.", "Enable Intel VT-x / AMD-V (SVM) in BIOS/UEFI if you need these features.")));
    }

    private static void Memory(RawData r, List<Finding> f)
    {
        var mem = r.Memory;
        var cat = L.T("Minne", "Memory");
        if (mem.Total == 0) return;
        // Bedöm det installerade minnet, inte det Windows kan använda (16 GB installerat = ca 15,5 GB användbart).
        var installed = mem.Installed;
        var gb = Math.Round(installed / Gb);
        var ramText = Format.Bytes(installed) + " RAM"
            + (installed - mem.Total > 0.25 * Gb ? L.T($" ({Format.Bytes(mem.Total)} användbart)", $" ({Format.Bytes(mem.Total)} usable)") : "");

        if (gb < 8)
            f.Add(new(Severity.Critical, cat, L.T("För lite arbetsminne", "Not enough memory"),
                L.T($"Datorn har {ramText}. Windows 11 med webbläsare och vanliga program behöver minst 8 GB.", $"This computer has {ramText}. Windows 11 with a browser and everyday programs needs at least 8 GB."),
                L.T("Uppgradera till 16 GB om datorn har lediga minnesplatser eller utbytbara moduler.", "Upgrade to 16 GB if the computer has free memory slots or replaceable modules.")));
        else if (gb < 16)
            f.Add(new(Severity.Info, cat, L.T("Arbetsminnet räcker för grundläggande användning", "Enough memory for basic use"),
                L.T($"{ramText}. 16 GB ger bättre marginal för många flikar, foto och spel.", $"{ramText}. 16 GB gives more headroom for many tabs, photos and games."),
                L.T("Överväg 16 GB vid behov.", "Consider 16 GB if needed.")));
        else
            f.Add(new(Severity.Good, cat, L.T("Gott om arbetsminne", "Plenty of memory"), $"{ramText}."));

        if (mem.UsedPercent > 85)
            f.Add(new(Severity.Warning, cat, L.T("Minnet är nästan fullt", "Memory is almost full"),
                L.T($"{Format.Percent(mem.UsedPercent)} av minnet används just nu. Windows börjar då använda växlingsfilen, vilket gör datorn långsam.", $"{Format.Percent(mem.UsedPercent)} of memory is in use right now. Windows then starts using the page file, which slows the computer down."),
                L.T("Stäng program och flikar du inte använder, eller utöka minnet.", "Close programs and tabs you are not using, or add more memory.")));

        var mods = mem.Modules.Where(x => x.Capacity > 0).ToList();
        bool soldered = mods.Any(x => x.Soldered) || mods.Any(x => x.Type.StartsWith("LPDDR"));

        if (mods.Count == 1 && !soldered)
            f.Add(new(Severity.Warning, cat, L.T("Minnet körs troligen i enkelkanal", "Memory is probably running in single channel"),
                L.T("Endast en minnesmodul är installerad. Med två likadana moduler (dual channel) fördubblas minnesbandbredden, vilket märks särskilt med integrerad grafik.", "Only one memory module is installed. Two identical modules (dual channel) double the memory bandwidth, which is especially noticeable with integrated graphics."),
                L.T($"Komplettera med en likadan modul ({Format.Bytes(mods[0].Capacity)} {mods[0].Type}{(mods[0].Speed > 0 ? $" {mods[0].Speed} MT/s" : "")}).", $"Add an identical module ({Format.Bytes(mods[0].Capacity)} {mods[0].Type}{(mods[0].Speed > 0 ? $" {mods[0].Speed} MT/s" : "")}).")));

        if (mods.Count >= 2 && mods.Select(x => x.Capacity).Distinct().Count() > 1)
            f.Add(new(Severity.Info, cat, L.T("Minnesmoduler av olika storlek", "Memory modules of different sizes"),
                L.T("Moduler med olika kapacitet kan göra att delar av minnet körs i enkelkanal.", "Modules with different capacities can make part of the memory run in single channel."),
                L.T("Använd helst moduler i matchade par.", "Preferably use modules in matched pairs.")));

        var slow = mods.FirstOrDefault(x => x.Speed > 0 && x.ConfiguredSpeed > 0 && x.ConfiguredSpeed < x.Speed * 0.9);
        if (slow is not null && !soldered)
            f.Add(new(Severity.Info, cat, L.T("Minnet körs under sin märkhastighet", "Memory is running below its rated speed"),
                L.T($"Modulerna klarar {slow.Speed} MT/s men körs i {slow.ConfiguredSpeed} MT/s.", $"The modules support {slow.Speed} MT/s but run at {slow.ConfiguredSpeed} MT/s."),
                L.T("Aktivera XMP (Intel) eller EXPO/DOCP (AMD) i BIOS/UEFI för att använda full hastighet – om moderkortet stöder det.", "Enable XMP (Intel) or EXPO/DOCP (AMD) in BIOS/UEFI to use the full speed – if the motherboard supports it.")));

        if (mem.Slots > mods.Count && mods.Count > 0 && !soldered)
        {
            var free = mem.Slots - mods.Count;
            f.Add(new(Severity.Good, cat, L.T("Lediga minnesplatser", "Free memory slots"),
                L.T($"{free} av {mem.Slots} platser är lediga{(mem.MaxCapacity > 0 ? $" – moderkortet stöder upp till {Format.Bytes(mem.MaxCapacity)}" : "")}. Minnet kan enkelt utökas.", $"{free} of {mem.Slots} slots are free{(mem.MaxCapacity > 0 ? $" – the motherboard supports up to {Format.Bytes(mem.MaxCapacity)}" : "")}. Memory is easy to expand.")));
        }
    }

    private static void Storage(RawData r, List<Finding> f)
    {
        var cat = L.T("Lagring", "Storage");

        var sys = r.Disks.FirstOrDefault(d => d.IsSystemDisk);
        if (sys is not null)
        {
            if (sys.IsHdd)
                f.Add(new(Severity.Critical, cat, L.T("Windows ligger på en mekanisk hårddisk", "Windows is installed on a mechanical hard drive"),
                    L.T($"Systemdisken \"{sys.Name}\" är en HDD. Det är den vanligaste orsaken till långsam uppstart och tröga program.", $"The system disk \"{sys.Name}\" is an HDD. This is the most common cause of slow startup and sluggish programs."),
                    L.T("Byt till en SSD – det är den uppgradering som ger mest märkbar skillnad för pengarna. Windows kan klonas över till den nya disken.", "Switch to an SSD – it is the upgrade that makes the biggest difference for the money. Windows can be cloned to the new disk.")));
            else if (sys.MediaType == "NVMe SSD")
                f.Add(new(Severity.Good, cat, L.T("Snabb systemdisk", "Fast system disk"), L.T($"Windows ligger på en NVMe SSD ({sys.Name}).", $"Windows is installed on an NVMe SSD ({sys.Name}).")));
            else if (sys.IsSsd)
                f.Add(new(Severity.Good, cat, L.T("Systemdisken är en SSD", "The system disk is an SSD"), $"{sys.Name} ({sys.BusType})."));
        }

        foreach (var d in r.Disks)
        {
            if (!d.IsHealthy)
                f.Add(new(d.HealthWarning ? Severity.Warning : Severity.Critical, cat, L.T($"Disken \"{d.Name}\" rapporterar problem", $"Disk \"{d.Name}\" reports problems"),
                    L.T($"Hälsostatus: {d.Health}. Disken kan vara på väg att gå sönder.", $"Health status: {d.Health}. The disk may be about to fail."),
                    L.T("Säkerhetskopiera viktiga filer omedelbart och planera ett diskbyte.", "Back up important files immediately and plan to replace the disk.")));
            if (d.WearPercent is >= 80)
                f.Add(new(Severity.Warning, cat, L.T($"SSD:n \"{d.Name}\" är sliten", $"SSD \"{d.Name}\" is worn"),
                    L.T($"Slitage: {d.WearPercent} % av beräknad livslängd är förbrukad.", $"Wear: {d.WearPercent}% of the expected lifespan has been used."),
                    L.T("Se till att du har säkerhetskopior och planera för ett byte.", "Make sure you have backups and plan for a replacement.")));
            if (d.TemperatureC is >= 70)
                f.Add(new(Severity.Warning, cat, L.T($"Disken \"{d.Name}\" är varm", $"Disk \"{d.Name}\" is hot"),
                    L.T($"Temperatur: {d.TemperatureC} °C.", $"Temperature: {d.TemperatureC} °C."),
                    L.T("Kontrollera luftflödet i datorn. NVMe-diskar mår bra av en kylfläns.", "Check the airflow in the computer. NVMe drives benefit from a heatsink.")));
        }

        foreach (var v in r.Volumes.Where(v => v.IsFixed))
        {
            var name = v.IsSystem ? L.T($"Systemenheten {v.Letter}", $"System drive {v.Letter}") : L.T($"Enheten {v.Letter}", $"Drive {v.Letter}");
            if (v.FreePercent < 5 || (v.IsSystem && v.Free < 10 * Gb))
                f.Add(new(Severity.Critical, cat, L.T($"{name} är nästan full", $"{name} is almost full"),
                    L.T($"Bara {Format.Bytes(v.Free)} ledigt ({Format.Percent(v.FreePercent)}).{(v.IsSystem ? " Windows behöver utrymme för uppdateringar och växlingsfil." : "")}", $"Only {Format.Bytes(v.Free)} free ({Format.Percent(v.FreePercent)}).{(v.IsSystem ? " Windows needs space for updates and the page file." : "")}"),
                    L.T("Kör Diskrensning / Lagringsinställningar (Inställningar › System › Lagring), töm papperskorgen och flytta stora filer.", "Run Disk Cleanup / Storage settings (Settings › System › Storage), empty the Recycle Bin and move large files.")));
            else if (v.FreePercent < 15)
                f.Add(new(Severity.Warning, cat, L.T($"{name} börjar bli full", $"{name} is getting full"),
                    L.T($"{Format.Bytes(v.Free)} ledigt av {Format.Bytes(v.Total)} ({Format.Percent(v.FreePercent)}).", $"{Format.Bytes(v.Free)} free of {Format.Bytes(v.Total)} ({Format.Percent(v.FreePercent)})."),
                    L.T("Aktivera Lagringsinkänning och rensa bort stora filer du inte behöver.", "Turn on Storage Sense and remove large files you do not need.")));
        }

        if (r.Disks.Count == 1 && sys is not null && sys.Size < 300_000_000_000 && r.Volumes.Any(v => v.IsSystem && v.FreePercent < 25))
            f.Add(new(Severity.Info, cat, L.T("Liten systemdisk", "Small system disk"),
                L.T($"Systemdisken är på {Format.DiskSize(sys.Size)}.", $"The system disk is {Format.DiskSize(sys.Size)}."),
                L.T("En större SSD (1 TB) ger utrymme för fler program och spel.", "A larger SSD (1 TB) gives you room for more programs and games.")));
    }

    private static void Graphics(RawData r, List<Finding> f)
    {
        var cat = L.T("Grafik", "Graphics");
        foreach (var g in r.Gpus.Where(g => !g.IsVirtual))
        {
            if (g.IsBasicDriver)
            {
                f.Add(new(Severity.Critical, cat, L.T("Grafikdrivrutin saknas", "Graphics driver missing"),
                    L.T("Windows använder sin grundläggande skärmdrivrutin. Det ger låg upplösning, dålig prestanda och ingen hårdvaruacceleration.", "Windows is using its basic display driver. This means low resolution, poor performance and no hardware acceleration."),
                    L.T("Installera drivrutinen från tillverkaren (NVIDIA, AMD, Intel) eller via Windows Update › Avancerade alternativ › Valfria uppdateringar.", "Install the driver from the manufacturer (NVIDIA, AMD, Intel) or from Windows Update › Advanced options › Optional updates.")));
                continue;
            }
            if (g.DriverDate is { } dd && (DateTime.Now - dd).TotalDays > 540)
                f.Add(new(Severity.Info, cat, L.T($"Gammal drivrutin för {g.Name}", $"Old driver for {g.Name}"),
                    L.T($"Drivrutinen ({g.DriverVersion}) är från {Format.Date(dd)} – {Format.Age(dd)}.", $"The driver ({g.DriverVersion}) is from {Format.Date(dd)} – {Format.Age(dd)}."),
                    L.T("Hämta senaste drivrutinen från grafikkortstillverkarens webbplats. Nyare drivrutiner rättar fel och förbättrar prestanda i spel.", "Download the latest driver from the graphics card manufacturer's website. Newer drivers fix bugs and improve performance in games.")));
        }
    }

    private static void Security(RawData r, List<Finding> f)
    {
        var s = r.Security;
        var cat = L.T("Säkerhet", "Security");

        var activeAv = s.Antivirus.Where(a => a.Enabled).ToList();
        var defenderOn = s.DefenderEnabled == true && s.DefenderRealtime != false;
        if (activeAv.Count == 0 && !defenderOn && (s.Antivirus.Count > 0 || s.DefenderEnabled is not null))
            f.Add(new(Severity.Critical, cat, L.T("Inget aktivt virusskydd", "No active antivirus"),
                L.T("Varken Microsoft Defender eller något annat antivirusprogram är påslaget.", "Neither Microsoft Defender nor any other antivirus program is turned on."),
                L.T("Öppna Windows-säkerhet › Skydd mot virus och hot och slå på realtidsskyddet.", "Open Windows Security › Virus & threat protection and turn on real-time protection.")));
        else if (activeAv.Count > 0 || defenderOn)
        {
            var names = activeAv.Count > 0 ? string.Join(", ", activeAv.Select(a => a.Name)) : "Microsoft Defender";
            f.Add(new(Severity.Good, cat, L.T("Virusskydd aktivt", "Antivirus active"), names));
        }

        if (s.DefenderRealtime == false && s.DefenderEnabled == true && activeAv.All(a => a.Name.Contains("Defender")))
            f.Add(new(Severity.Warning, cat, L.T("Realtidsskyddet är avstängt", "Real-time protection is turned off"),
                L.T("Defender är aktivt men skannar inte filer löpande.", "Defender is active but does not scan files continuously."),
                L.T("Slå på Realtidsskydd i Windows-säkerhet.", "Turn on Real-time protection in Windows Security.")));

        if (s.Antivirus.Any(a => a.Enabled && !a.UpToDate) || (defenderOn && s.SignatureAgeDays is > 7))
            f.Add(new(Severity.Warning, cat, L.T("Virusdefinitionerna är inaktuella", "Virus definitions are out of date"),
                s.SignatureAgeDays is > 0 ? L.T($"Defenders definitioner är {s.SignatureAgeDays} dagar gamla.", $"Defender's definitions are {s.SignatureAgeDays} days old.") : L.T("Antivirusprogrammet rapporterar inaktuella definitioner.", "The antivirus program reports outdated definitions."),
                L.T("Kör Windows Update eller uppdatera antivirusprogrammet manuellt.", "Run Windows Update or update the antivirus program manually.")));

        var fwOff = new List<string>();
        if (s.FirewallPrivate == false) fwOff.Add(L.T("privat", "private"));
        if (s.FirewallPublic == false) fwOff.Add(L.T("offentligt", "public"));
        if (s.FirewallDomain == false && r.Machine.PartOfDomain) fwOff.Add(L.T("domän", "domain"));
        if (fwOff.Count > 0 && s.FirewallProducts.Count == 0)
            f.Add(new(Severity.Warning, cat, L.T("Brandväggen är avstängd", "The firewall is turned off"),
                L.T($"Windows-brandväggen är av för nätverksprofil: {string.Join(", ", fwOff)}.", $"Windows Firewall is off for these network profiles: {string.Join(", ", fwOff)}."),
                L.T("Slå på brandväggen i Windows-säkerhet › Brandvägg och nätverksskydd.", "Turn on the firewall in Windows Security › Firewall & network protection.")));

        if (s.Uac == false)
            f.Add(new(Severity.Warning, cat, L.T("Användarkontokontroll (UAC) är avstängd", "User Account Control (UAC) is turned off"),
                L.T("Program kan då göra ändringar i systemet utan att fråga.", "Programs can then make changes to the system without asking."),
                L.T("Slå på UAC under Kontrollpanelen › Användarkonton › Ändra inställningar för Användarkontokontroll.", "Turn on UAC under Control Panel › User Accounts › Change User Account Control settings.")));

        if (s.TpmPresent == false)
            f.Add(new(Severity.Warning, cat, L.T("Ingen TPM hittades", "No TPM found"),
                L.T("TPM 2.0 krävs för Windows 11 och används av BitLocker och Windows Hello.", "TPM 2.0 is required for Windows 11 and is used by BitLocker and Windows Hello."),
                L.T("Många datorer har en firmware-TPM (Intel PTT / AMD fTPM) som kan aktiveras i BIOS/UEFI.", "Many computers have a firmware TPM (Intel PTT / AMD fTPM) that can be enabled in BIOS/UEFI.")));
        else if (s.TpmPresent == true && s.TpmVersion == "1.2")
            f.Add(new(Severity.Info, cat, L.T("Äldre TPM (1.2)", "Older TPM (1.2)"), L.T("Windows 11 kräver TPM 2.0.", "Windows 11 requires TPM 2.0."), L.T("Kontrollera om en BIOS-uppdatering kan uppgradera TPM till 2.0.", "Check whether a BIOS update can upgrade the TPM to 2.0.")));

        if (s.BitLockerOn == false && r.Machine.IsLaptop)
            f.Add(new(Severity.Info, cat, L.T("Systemdisken är inte krypterad", "The system disk is not encrypted"),
                L.T("Om en bärbar dator blir stulen kan någon läsa filerna genom att flytta disken till en annan dator.", "If a laptop is stolen, someone can read the files by moving the disk to another computer."),
                L.T("Aktivera BitLocker eller Enhetskryptering (Inställningar › Sekretess och säkerhet › Enhetskryptering) om din Windows-utgåva stöder det. Spara återställningsnyckeln säkert.", "Turn on BitLocker or Device encryption (Settings › Privacy & security › Device encryption) if your Windows edition supports it. Keep the recovery key in a safe place.")));
        else if (s.BitLockerOn == true)
            f.Add(new(Severity.Good, cat, L.T("Systemdisken är krypterad", "The system disk is encrypted"), L.T("BitLocker skyddar filerna om datorn blir stulen.", "BitLocker protects your files if the computer is stolen.")));

        if (s.MemoryIntegrity == false && r.Machine.IsWindows11)
            f.Add(new(Severity.Info, cat, L.T("Minnesintegritet är avstängd", "Memory integrity is turned off"),
                L.T("Minnesintegritet (en del av Kärnisolering) hindrar skadlig kod från att ta sig in i Windows kärna via drivrutiner.", "Memory integrity (part of Core isolation) stops malicious code from getting into the Windows kernel through drivers."),
                L.T("Slå på den i Windows-säkerhet › Enhetssäkerhet › Kärnisolering › Minnesintegritet och starta om. Går den inte att slå på visas vilka gamla drivrutiner som hindrar.", "Turn it on in Windows Security › Device security › Core isolation › Memory integrity and restart. If it cannot be turned on, Windows shows which old drivers are blocking it.")));
        else if (s.MemoryIntegrity == true)
            f.Add(new(Severity.Good, cat, L.T("Minnesintegritet är påslagen", "Memory integrity is turned on"), L.T("Kärnisolering skyddar Windows kärna mot skadliga drivrutiner.", "Core isolation protects the Windows kernel against malicious drivers.")));
    }

    private static void Firmware(RawData r, List<Finding> f)
    {
        var m = r.Machine;
        const string cat = "Firmware";

        if (m.FirmwareType.StartsWith("BIOS"))
            f.Add(new(Severity.Warning, cat, L.T("Datorn startar i äldre BIOS-läge", "The computer starts in legacy BIOS mode"),
                L.T("Legacy-BIOS saknar Secure Boot och krävs inte av något modernt system. Windows 11 kräver UEFI.", "Legacy BIOS lacks Secure Boot and is not needed by any modern system. Windows 11 requires UEFI."),
                L.T("Disken kan konverteras från MBR till GPT med verktyget mbr2gpt, därefter kan UEFI-läge väljas i BIOS. Gör en säkerhetskopia först.", "The disk can be converted from MBR to GPT with the mbr2gpt tool, after which UEFI mode can be selected in BIOS. Make a backup first.")));
        else if (m.SecureBoot == false)
            f.Add(new(Severity.Warning, cat, L.T("Secure Boot är avstängt", "Secure Boot is turned off"),
                L.T("Secure Boot skyddar mot skadlig kod som startar före Windows (rootkits).", "Secure Boot protects against malicious code that starts before Windows (rootkits)."),
                L.T("Aktivera Secure Boot i UEFI-inställningarna.", "Enable Secure Boot in the UEFI settings.")));

        if (m.BiosDate is { } bd && (DateTime.Now - bd).TotalDays > 365 * 3)
            f.Add(new(Severity.Info, cat, L.T("BIOS/UEFI är gammalt", "BIOS/UEFI is old"),
                L.T($"Firmware-versionen {m.BiosVersion} är från {Format.Date(bd)} ({Format.Age(bd)}).", $"Firmware version {m.BiosVersion} is from {Format.Date(bd)} ({Format.Age(bd)})."),
                L.T($"Se om {(m.BoardManufacturer.Length > 0 ? m.BoardManufacturer : m.Manufacturer)} har en nyare version. BIOS-uppdateringar rättar ofta säkerhetshål och stabilitetsproblem – följ tillverkarens instruktioner noga.", $"Check whether {(m.BoardManufacturer.Length > 0 ? m.BoardManufacturer : m.Manufacturer)} has a newer version. BIOS updates often fix security holes and stability problems – follow the manufacturer's instructions carefully.")));
    }

    private static void Battery(RawData r, List<Finding> f)
    {
        var b = r.Battery;
        if (!b.Present || b.HealthPercent is not { } health) return;
        var cat = L.T("Batteri", "Battery");

        if (health < 60)
            f.Add(new(Severity.Warning, cat, L.T("Batteriet är kraftigt slitet", "The battery is badly worn"),
                L.T($"Batteriet rymmer bara {Format.Percent(health)} av sin ursprungliga kapacitet.", $"The battery only holds {Format.Percent(health)} of its original capacity."),
                L.T("Ett nytt batteri ger tillbaka den ursprungliga drifttiden.", "A new battery restores the original battery life.")));
        else if (health < 80)
            f.Add(new(Severity.Info, cat, L.T("Batteriet har tappat kapacitet", "The battery has lost capacity"),
                L.T($"Batteriet rymmer {Format.Percent(health)} av sin ursprungliga kapacitet.", $"The battery holds {Format.Percent(health)} of its original capacity."),
                L.T("Undvik att ha datorn laddad till 100 % och varm under lång tid – många tillverkare har en laddgräns (t.ex. 80 %) i sitt verktyg.", "Avoid keeping the computer charged to 100% and warm for long periods – many manufacturers offer a charge limit (e.g. 80%) in their own tool.")));
        else
            f.Add(new(Severity.Good, cat, L.T("Batteriet är i gott skick", "The battery is in good condition"), L.T($"{Format.Percent(health)} av ursprunglig kapacitet.", $"{Format.Percent(health)} of original capacity.")));
    }

    private static void Stability(RawData r, List<Finding> f)
    {
        var s = r.Stability;
        var cat = L.T("Stabilitet", "Stability");

        if (s.BlueScreens is { } bsod && bsod >= 1)
            f.Add(new(bsod >= 3 ? Severity.Critical : Severity.Warning, cat,
                bsod == 1 ? L.T("Datorn har fått en blåskärm", "The computer has had a blue screen") : L.T($"Datorn har fått {bsod} blåskärmar", $"The computer has had {bsod} blue screens"),
                L.T($"Senaste {StabilityData.Days} dagarna, senast {Format.DateAndTime(s.LastBlueScreen)}. Blåskärmar beror oftast på en drivrutin, minnet, disken eller överhettning.", $"In the last {StabilityData.Days} days, most recently {Format.DateAndTime(s.LastBlueScreen)}. Blue screens are usually caused by a driver, the memory, the disk or overheating."),
                L.T("Uppdatera drivrutiner (särskilt grafik och chipset) och BIOS. Kör Windows minnesdiagnostik (skriv mdsched i Start). Felkoden finns i Loggboken › Windows-loggar › System (källa BugCheck).", "Update your drivers (especially graphics and chipset) and BIOS. Run Windows Memory Diagnostic (type mdsched in Start). The error code is in Event Viewer › Windows Logs › System (source BugCheck).")));
        else if (s.BlueScreens == 0 && s.UnexpectedShutdowns == 0)
            f.Add(new(Severity.Good, cat, L.T("Stabil dator", "Stable computer"), L.T($"Inga blåskärmar eller oväntade avstängningar senaste {StabilityData.Days} dagarna.", $"No blue screens or unexpected shutdowns in the last {StabilityData.Days} days.")));

        // Kernel-Power 41 loggas även efter en blåskärm – räkna bara de övriga.
        var other = (s.UnexpectedShutdowns ?? 0) - (s.BlueScreens ?? 0);
        if (other >= 2)
            f.Add(new(Severity.Info, cat, L.T($"Datorn har stängts av oväntat {other} gånger", $"The computer has shut down unexpectedly {other} times"),
                L.T($"Senaste {StabilityData.Days} dagarna startade Windows om utan att ha stängts av korrekt, senast {Format.DateAndTime(s.LastUnexpectedShutdown)}.", $"In the last {StabilityData.Days} days, Windows restarted without having been shut down properly, most recently {Format.DateAndTime(s.LastUnexpectedShutdown)}."),
                L.T("Det kan bero på strömavbrott, att datorn stängts av med strömknappen eller att den hängt sig. Händer det av sig själv kan det vara överhettning eller nätaggregatet.", "This can be caused by a power cut, by turning the computer off with the power button, or by the computer freezing. If it happens by itself, it may be overheating or the power supply.")));

        var broken = s.ProblemDevices.Where(d => !d.IsDisabledByUser).ToList();
        if (broken.Count > 0)
        {
            var names = string.Join(", ", broken.Take(4).Select(d => $"{d.Name} ({d.Problem.ToLowerInvariant()})"));
            if (broken.Count > 4) names += L.T($" och {broken.Count - 4} till", $" and {broken.Count - 4} more");
            f.Add(new(Severity.Warning, cat,
                broken.Count == 1 ? L.T("En enhet fungerar inte som den ska", "One device is not working properly") : L.T($"{broken.Count} enheter fungerar inte som de ska", $"{broken.Count} devices are not working properly"),
                L.T($"Enhetshanteraren visar problem med: {names}.", $"Device Manager shows problems with: {names}."),
                L.T("Öppna Enhetshanteraren (högerklicka på Start). Enheter med gul triangel behöver oftast en drivrutin från tillverkaren eller från Windows Update › Avancerade alternativ › Valfria uppdateringar.", "Open Device Manager (right-click Start). Devices with a yellow triangle usually need a driver from the manufacturer or from Windows Update › Advanced options › Optional updates.")));
        }
    }

    private static void Network(RawData r, List<Finding> f)
    {
        var cat = L.T("Nätverk", "Network");
        var primary = r.Network.FirstOrDefault(n => n.Gateway.Length > 0);
        if (primary is null) return;

        if (!primary.IsWireless && primary.Speed is > 0 and <= 100_000_000)
            f.Add(new(Severity.Info, cat, L.T("Nätverkskabeln går i 100 Mbit/s", "The network cable is running at 100 Mbit/s"),
                L.T($"\"{primary.Name}\" är ansluten med {Format.LinkSpeed(primary.Speed)}. Det begränsar internet över 100 Mbit/s.", $"\"{primary.Name}\" is connected at {Format.LinkSpeed(primary.Speed)}. This limits internet connections faster than 100 Mbit/s."),
                L.T("Byt till en Cat5e/Cat6-kabel och kontrollera att routern/switchen stöder gigabit.", "Switch to a Cat5e/Cat6 cable and check that the router/switch supports gigabit.")));
    }
}
