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
                f.Add(new(Severity.Critical, cat, "Windows 10 får inte längre säkerhetsuppdateringar",
                    $"Datorn kör {m.OsName} ({m.OsDisplayVersion}). Microsofts ordinarie support för Windows 10 upphörde {Format.Date(w.End)}.",
                    "Uppgradera till Windows 11 (gratis om datorn uppfyller kraven), eller anslut till Extended Security Updates (ESU) som tillfällig lösning."));
                break;
            case { Status: SupportStatus.Ended } w:
                f.Add(new(Severity.Critical, cat, "Windows 11-versionen får inte längre säkerhetsuppdateringar",
                    $"Version {m.OsDisplayVersion} (build {m.BuildNumber}) av {m.OsName} fick sin sista säkerhetsuppdatering {Format.Date(w.End)}.",
                    "Öppna Inställningar › Windows Update och installera den senaste funktionsuppdateringen. Den är gratis och dina filer och program finns kvar."));
                break;
            case { Status: SupportStatus.EndingSoon } w:
                f.Add(new(Severity.Warning, cat, "Windows-versionen når snart slutet av sin support",
                    $"Version {m.OsDisplayVersion} (build {m.BuildNumber}) får säkerhetsuppdateringar till {Format.Date(w.End)}.",
                    "Installera den senaste funktionsuppdateringen via Inställningar › Windows Update innan dess."));
                break;
            case { Status: SupportStatus.Supported }:
                f.Add(new(Severity.Good, cat, "Windows-versionen får säkerhetsuppdateringar",
                    $"{m.OsName} {m.OsDisplayVersion} (build {m.BuildNumber}.{m.Ubr})."));
                break;
        }

        if (m.Activated == false)
            f.Add(new(Severity.Warning, cat, "Windows är inte aktiverat",
                "Ett oaktiverat Windows har begränsade anpassningsmöjligheter och visar påminnelser.",
                "Gå till Inställningar › System › Aktivering och ange en giltig produktnyckel eller logga in med det Microsoft-konto som licensen är kopplad till."));

        if (m.LastUpdate is { } lu)
        {
            var days = (DateTime.Now - lu).TotalDays;
            if (days > 90)
                f.Add(new(Severity.Critical, cat, "Inga uppdateringar på länge",
                    $"Senaste installerade uppdateringen ({m.LastUpdateId}) är från {Format.Date(lu)} – {Format.Age(lu)}.",
                    "Kör Windows Update och kontrollera att uppdateringar inte är pausade."));
            else if (days > 45)
                f.Add(new(Severity.Warning, cat, "Windows Update kan ligga efter",
                    $"Senaste installerade uppdateringen är från {Format.Date(lu)} ({Format.Age(lu)}). Microsoft släpper säkerhetsuppdateringar varje månad.",
                    "Öppna Inställningar › Windows Update och sök efter uppdateringar."));
        }

        if (m.PendingReboot)
            f.Add(new(Severity.Warning, cat, "Omstart krävs",
                "Windows väntar på en omstart för att slutföra installationen av uppdateringar.",
                "Starta om datorn när det passar så att uppdateringarna börjar gälla."));

        if (m.Uptime is { TotalDays: > 14 } up)
            f.Add(new(Severity.Info, cat, "Datorn har inte startats om på länge",
                $"Drifttid: {Format.Duration(up)}. Snabbstart gör att \"Stäng av\" inte nollställer systemet helt.",
                "Välj Starta om (inte Stäng av) ibland – det frigör minne och slutför uppdateringar."));

        if (m.StartupItems.Count > 12)
            f.Add(new(Severity.Warning, cat, "Många program startar automatiskt",
                $"{m.StartupItems.Count} program startar med Windows, vilket ger längre uppstart och mer minne i bakgrunden.",
                "Öppna Aktivitetshanteraren › Autostartade appar och inaktivera det du inte behöver direkt vid start."));
        else if (m.StartupItems.Count > 7)
            f.Add(new(Severity.Info, cat, "Flera program startar automatiskt",
                $"{m.StartupItems.Count} program startar med Windows.",
                "Se över listan i Aktivitetshanteraren › Autostartade appar och stäng av det som inte behövs."));

        if (m.PowerSaver && !m.IsLaptop)
            f.Add(new(Severity.Info, cat, "Energisparläge på en stationär dator",
                "Energischemat \"Energisparläge\" begränsar processorns prestanda.",
                "Välj Balanserat under Kontrollpanelen › Energialternativ om du vill ha full prestanda."));

        if (m.InstallDate is { } inst && (DateTime.Now - inst).TotalDays > 365 * 5)
            f.Add(new(Severity.Info, cat, "Gammal Windows-installation",
                $"Windows installerades {Format.Date(inst)}. Äldre installationer samlar ofta på sig program och inställningar som gör datorn långsammare.",
                "Överväg Inställningar › System › Återställning › \"Återställ den här datorn\" (behåll filer) om datorn känns trög."));
    }

    private static void Cpu(RawData r, List<Finding> f)
    {
        var c = r.Cpu;
        const string cat = "Processor";
        if (c.Cores == 0) return;

        if (c.Cores <= 2)
            f.Add(new(Severity.Warning, cat, "Få processorkärnor",
                $"{c.Name} har {c.Cores} kärnor / {c.Threads} trådar. Moderna program och webbläsare drar nytta av fler kärnor.",
                "Begränsa antalet program som körs samtidigt. Vid nästa datorbyte: minst 6 kärnor rekommenderas."));
        else if (c.Cores >= 8)
            f.Add(new(Severity.Good, cat, "Kraftfull processor", $"{c.Cores} kärnor och {c.Threads} trådar."));

        if (c.LoadPercent is > 80)
            f.Add(new(Severity.Info, cat, "Hög processorbelastning just nu",
                $"Processorn var belastad till {c.LoadPercent} % (mätt under en sekund innan insamlingen, PcInfo själv inte medräknat).",
                "Kontrollera i Aktivitetshanteraren vilka program som använder mest processor."));

        if (c.VirtualizationEnabled == false)
            f.Add(new(Severity.Info, cat, "Virtualisering är avstängd i BIOS/UEFI",
                "Krävs för t.ex. WSL, Windows-sandlåda, Hyper-V, Android-appar och vissa säkerhetsfunktioner (VBS).",
                "Aktivera Intel VT-x / AMD-V (SVM) i BIOS/UEFI om du behöver dessa funktioner."));
    }

    private static void Memory(RawData r, List<Finding> f)
    {
        var mem = r.Memory;
        const string cat = "Minne";
        if (mem.Total == 0) return;
        // Bedöm det installerade minnet, inte det Windows kan använda (16 GB installerat = ca 15,5 GB användbart).
        var installed = mem.Installed;
        var gb = Math.Round(installed / Gb);
        var ramText = Format.Bytes(installed) + " RAM"
            + (installed - mem.Total > 0.25 * Gb ? $" ({Format.Bytes(mem.Total)} användbart)" : "");

        if (gb < 8)
            f.Add(new(Severity.Critical, cat, "För lite arbetsminne",
                $"Datorn har {ramText}. Windows 11 med webbläsare och vanliga program behöver minst 8 GB.",
                "Uppgradera till 16 GB om datorn har lediga minnesplatser eller utbytbara moduler."));
        else if (gb < 16)
            f.Add(new(Severity.Info, cat, "Arbetsminnet räcker för grundläggande användning",
                $"{ramText}. 16 GB ger bättre marginal för många flikar, foto och spel.",
                "Överväg 16 GB vid behov."));
        else
            f.Add(new(Severity.Good, cat, "Gott om arbetsminne", $"{ramText}."));

        if (mem.UsedPercent > 85)
            f.Add(new(Severity.Warning, cat, "Minnet är nästan fullt",
                $"{Format.Percent(mem.UsedPercent)} av minnet används just nu. Windows börjar då använda växlingsfilen, vilket gör datorn långsam.",
                "Stäng program och flikar du inte använder, eller utöka minnet."));

        var mods = mem.Modules.Where(x => x.Capacity > 0).ToList();
        bool soldered = mods.Any(x => x.FormFactor == "Inlött") || mods.Any(x => x.Type.StartsWith("LPDDR"));

        if (mods.Count == 1 && !soldered)
            f.Add(new(Severity.Warning, cat, "Minnet körs troligen i enkelkanal",
                "Endast en minnesmodul är installerad. Med två likadana moduler (dual channel) fördubblas minnesbandbredden, vilket märks särskilt med integrerad grafik.",
                $"Komplettera med en likadan modul ({Format.Bytes(mods[0].Capacity)} {mods[0].Type}{(mods[0].Speed > 0 ? $" {mods[0].Speed} MT/s" : "")})."));

        if (mods.Count >= 2 && mods.Select(x => x.Capacity).Distinct().Count() > 1)
            f.Add(new(Severity.Info, cat, "Minnesmoduler av olika storlek",
                "Moduler med olika kapacitet kan göra att delar av minnet körs i enkelkanal.",
                "Använd helst moduler i matchade par."));

        var slow = mods.FirstOrDefault(x => x.Speed > 0 && x.ConfiguredSpeed > 0 && x.ConfiguredSpeed < x.Speed * 0.9);
        if (slow is not null && !soldered)
            f.Add(new(Severity.Info, cat, "Minnet körs under sin märkhastighet",
                $"Modulerna klarar {slow.Speed} MT/s men körs i {slow.ConfiguredSpeed} MT/s.",
                "Aktivera XMP (Intel) eller EXPO/DOCP (AMD) i BIOS/UEFI för att använda full hastighet – om moderkortet stöder det."));

        if (mem.Slots > mods.Count && mods.Count > 0 && !soldered)
        {
            var free = mem.Slots - mods.Count;
            f.Add(new(Severity.Good, cat, "Lediga minnesplatser",
                $"{free} av {mem.Slots} platser är lediga{(mem.MaxCapacity > 0 ? $" – moderkortet stöder upp till {Format.Bytes(mem.MaxCapacity)}" : "")}. Minnet kan enkelt utökas."));
        }
    }

    private static void Storage(RawData r, List<Finding> f)
    {
        const string cat = "Lagring";

        var sys = r.Disks.FirstOrDefault(d => d.IsSystemDisk);
        if (sys is not null)
        {
            if (sys.IsHdd)
                f.Add(new(Severity.Critical, cat, "Windows ligger på en mekanisk hårddisk",
                    $"Systemdisken \"{sys.Name}\" är en HDD. Det är den vanligaste orsaken till långsam uppstart och tröga program.",
                    "Byt till en SSD – det är den uppgradering som ger mest märkbar skillnad för pengarna. Windows kan klonas över till den nya disken."));
            else if (sys.MediaType == "NVMe SSD")
                f.Add(new(Severity.Good, cat, "Snabb systemdisk", $"Windows ligger på en NVMe SSD ({sys.Name})."));
            else if (sys.IsSsd)
                f.Add(new(Severity.Good, cat, "Systemdisken är en SSD", $"{sys.Name} ({sys.BusType})."));
        }

        foreach (var d in r.Disks)
        {
            if (!d.IsHealthy)
                f.Add(new(d.HealthWarning ? Severity.Warning : Severity.Critical, cat, $"Disken \"{d.Name}\" rapporterar problem",
                    $"Hälsostatus: {d.Health}. Disken kan vara på väg att gå sönder.",
                    "Säkerhetskopiera viktiga filer omedelbart och planera ett diskbyte."));
            if (d.WearPercent is >= 80)
                f.Add(new(Severity.Warning, cat, $"SSD:n \"{d.Name}\" är sliten",
                    $"Slitage: {d.WearPercent} % av beräknad livslängd är förbrukad.",
                    "Se till att du har säkerhetskopior och planera för ett byte."));
            if (d.TemperatureC is >= 70)
                f.Add(new(Severity.Warning, cat, $"Disken \"{d.Name}\" är varm",
                    $"Temperatur: {d.TemperatureC} °C.",
                    "Kontrollera luftflödet i datorn. NVMe-diskar mår bra av en kylfläns."));
        }

        foreach (var v in r.Volumes.Where(v => v.DriveType == "Lokal disk"))
        {
            var name = v.IsSystem ? $"Systemenheten {v.Letter}" : $"Enheten {v.Letter}";
            if (v.FreePercent < 5 || (v.IsSystem && v.Free < 10 * Gb))
                f.Add(new(Severity.Critical, cat, $"{name} är nästan full",
                    $"Bara {Format.Bytes(v.Free)} ledigt ({Format.Percent(v.FreePercent)}).{(v.IsSystem ? " Windows behöver utrymme för uppdateringar och växlingsfil." : "")}",
                    "Kör Diskrensning / Lagringsinställningar (Inställningar › System › Lagring), töm papperskorgen och flytta stora filer."));
            else if (v.FreePercent < 15)
                f.Add(new(Severity.Warning, cat, $"{name} börjar bli full",
                    $"{Format.Bytes(v.Free)} ledigt av {Format.Bytes(v.Total)} ({Format.Percent(v.FreePercent)}).",
                    "Aktivera Lagringsinkänning och rensa bort stora filer du inte behöver."));
        }

        if (r.Disks.Count == 1 && sys is not null && sys.Size < 300_000_000_000 && r.Volumes.Any(v => v.IsSystem && v.FreePercent < 25))
            f.Add(new(Severity.Info, cat, "Liten systemdisk",
                $"Systemdisken är på {Format.DiskSize(sys.Size)}.",
                "En större SSD (1 TB) ger utrymme för fler program och spel."));
    }

    private static void Graphics(RawData r, List<Finding> f)
    {
        const string cat = "Grafik";
        foreach (var g in r.Gpus.Where(g => !g.IsVirtual))
        {
            if (g.IsBasicDriver)
            {
                f.Add(new(Severity.Critical, cat, "Grafikdrivrutin saknas",
                    "Windows använder sin grundläggande skärmdrivrutin. Det ger låg upplösning, dålig prestanda och ingen hårdvaruacceleration.",
                    "Installera drivrutinen från tillverkaren (NVIDIA, AMD, Intel) eller via Windows Update › Avancerade alternativ › Valfria uppdateringar."));
                continue;
            }
            if (g.DriverDate is { } dd && (DateTime.Now - dd).TotalDays > 540)
                f.Add(new(Severity.Info, cat, $"Gammal drivrutin för {g.Name}",
                    $"Drivrutinen ({g.DriverVersion}) är från {Format.Date(dd)} – {Format.Age(dd)}.",
                    "Hämta senaste drivrutinen från grafikkortstillverkarens webbplats. Nyare drivrutiner rättar fel och förbättrar prestanda i spel."));
        }
    }

    private static void Security(RawData r, List<Finding> f)
    {
        var s = r.Security;
        const string cat = "Säkerhet";

        var activeAv = s.Antivirus.Where(a => a.Enabled).ToList();
        var defenderOn = s.DefenderEnabled == true && s.DefenderRealtime != false;
        if (activeAv.Count == 0 && !defenderOn && (s.Antivirus.Count > 0 || s.DefenderEnabled is not null))
            f.Add(new(Severity.Critical, cat, "Inget aktivt virusskydd",
                "Varken Microsoft Defender eller något annat antivirusprogram är påslaget.",
                "Öppna Windows-säkerhet › Skydd mot virus och hot och slå på realtidsskyddet."));
        else if (activeAv.Count > 0 || defenderOn)
        {
            var names = activeAv.Count > 0 ? string.Join(", ", activeAv.Select(a => a.Name)) : "Microsoft Defender";
            f.Add(new(Severity.Good, cat, "Virusskydd aktivt", names));
        }

        if (s.DefenderRealtime == false && s.DefenderEnabled == true && activeAv.All(a => a.Name.Contains("Defender")))
            f.Add(new(Severity.Warning, cat, "Realtidsskyddet är avstängt",
                "Defender är aktivt men skannar inte filer löpande.",
                "Slå på Realtidsskydd i Windows-säkerhet."));

        if (s.Antivirus.Any(a => a.Enabled && !a.UpToDate) || (defenderOn && s.SignatureAgeDays is > 7))
            f.Add(new(Severity.Warning, cat, "Virusdefinitionerna är inaktuella",
                s.SignatureAgeDays is > 0 ? $"Defenders definitioner är {s.SignatureAgeDays} dagar gamla." : "Antivirusprogrammet rapporterar inaktuella definitioner.",
                "Kör Windows Update eller uppdatera antivirusprogrammet manuellt."));

        var fwOff = new List<string>();
        if (s.FirewallPrivate == false) fwOff.Add("privat");
        if (s.FirewallPublic == false) fwOff.Add("offentligt");
        if (s.FirewallDomain == false && r.Machine.Domain.Length > 0 && !r.Machine.Domain.Contains("arbetsgrupp")) fwOff.Add("domän");
        if (fwOff.Count > 0 && s.FirewallProducts.Count == 0)
            f.Add(new(Severity.Warning, cat, "Brandväggen är avstängd",
                $"Windows-brandväggen är av för nätverksprofil: {string.Join(", ", fwOff)}.",
                "Slå på brandväggen i Windows-säkerhet › Brandvägg och nätverksskydd."));

        if (s.Uac == false)
            f.Add(new(Severity.Warning, cat, "Användarkontokontroll (UAC) är avstängd",
                "Program kan då göra ändringar i systemet utan att fråga.",
                "Slå på UAC under Kontrollpanelen › Användarkonton › Ändra inställningar för Användarkontokontroll."));

        if (s.TpmPresent == false)
            f.Add(new(Severity.Warning, cat, "Ingen TPM hittades",
                "TPM 2.0 krävs för Windows 11 och används av BitLocker och Windows Hello.",
                "Många datorer har en firmware-TPM (Intel PTT / AMD fTPM) som kan aktiveras i BIOS/UEFI."));
        else if (s.TpmPresent == true && s.TpmVersion == "1.2")
            f.Add(new(Severity.Info, cat, "Äldre TPM (1.2)", "Windows 11 kräver TPM 2.0.", "Kontrollera om en BIOS-uppdatering kan uppgradera TPM till 2.0."));

        if (s.BitLockerOn == false && r.Machine.IsLaptop)
            f.Add(new(Severity.Info, cat, "Systemdisken är inte krypterad",
                "Om en bärbar dator blir stulen kan någon läsa filerna genom att flytta disken till en annan dator.",
                "Aktivera BitLocker eller Enhetskryptering (Inställningar › Sekretess och säkerhet › Enhetskryptering) om din Windows-utgåva stöder det. Spara återställningsnyckeln säkert."));
        else if (s.BitLockerOn == true)
            f.Add(new(Severity.Good, cat, "Systemdisken är krypterad", "BitLocker skyddar filerna om datorn blir stulen."));

        if (s.MemoryIntegrity == false && r.Machine.IsWindows11)
            f.Add(new(Severity.Info, cat, "Minnesintegritet är avstängd",
                "Minnesintegritet (en del av Kärnisolering) hindrar skadlig kod från att ta sig in i Windows kärna via drivrutiner.",
                "Slå på den i Windows-säkerhet › Enhetssäkerhet › Kärnisolering › Minnesintegritet och starta om. Går den inte att slå på visas vilka gamla drivrutiner som hindrar."));
        else if (s.MemoryIntegrity == true)
            f.Add(new(Severity.Good, cat, "Minnesintegritet är påslagen", "Kärnisolering skyddar Windows kärna mot skadliga drivrutiner."));
    }

    private static void Firmware(RawData r, List<Finding> f)
    {
        var m = r.Machine;
        const string cat = "Firmware";

        if (m.FirmwareType.StartsWith("BIOS"))
            f.Add(new(Severity.Warning, cat, "Datorn startar i äldre BIOS-läge",
                "Legacy-BIOS saknar Secure Boot och krävs inte av något modernt system. Windows 11 kräver UEFI.",
                "Disken kan konverteras från MBR till GPT med verktyget mbr2gpt, därefter kan UEFI-läge väljas i BIOS. Gör en säkerhetskopia först."));
        else if (m.SecureBoot == false)
            f.Add(new(Severity.Warning, cat, "Secure Boot är avstängt",
                "Secure Boot skyddar mot skadlig kod som startar före Windows (rootkits).",
                "Aktivera Secure Boot i UEFI-inställningarna."));

        if (m.BiosDate is { } bd && (DateTime.Now - bd).TotalDays > 365 * 3)
            f.Add(new(Severity.Info, cat, "BIOS/UEFI är gammalt",
                $"Firmware-versionen {m.BiosVersion} är från {Format.Date(bd)} ({Format.Age(bd)}).",
                $"Se om {(m.BoardManufacturer.Length > 0 ? m.BoardManufacturer : m.Manufacturer)} har en nyare version. BIOS-uppdateringar rättar ofta säkerhetshål och stabilitetsproblem – följ tillverkarens instruktioner noga."));
    }

    private static void Battery(RawData r, List<Finding> f)
    {
        var b = r.Battery;
        if (!b.Present || b.HealthPercent is not { } health) return;
        const string cat = "Batteri";

        if (health < 60)
            f.Add(new(Severity.Warning, cat, "Batteriet är kraftigt slitet",
                $"Batteriet rymmer bara {Format.Percent(health)} av sin ursprungliga kapacitet.",
                "Ett nytt batteri ger tillbaka den ursprungliga drifttiden."));
        else if (health < 80)
            f.Add(new(Severity.Info, cat, "Batteriet har tappat kapacitet",
                $"Batteriet rymmer {Format.Percent(health)} av sin ursprungliga kapacitet.",
                "Undvik att ha datorn laddad till 100 % och varm under lång tid – många tillverkare har en laddgräns (t.ex. 80 %) i sitt verktyg."));
        else
            f.Add(new(Severity.Good, cat, "Batteriet är i gott skick", $"{Format.Percent(health)} av ursprunglig kapacitet."));
    }

    private static void Stability(RawData r, List<Finding> f)
    {
        var s = r.Stability;
        const string cat = "Stabilitet";

        if (s.BlueScreens is { } bsod && bsod >= 1)
            f.Add(new(bsod >= 3 ? Severity.Critical : Severity.Warning, cat,
                bsod == 1 ? "Datorn har fått en blåskärm" : $"Datorn har fått {bsod} blåskärmar",
                $"Senaste {StabilityData.Days} dagarna, senast {Format.DateAndTime(s.LastBlueScreen)}. Blåskärmar beror oftast på en drivrutin, minnet, disken eller överhettning.",
                "Uppdatera drivrutiner (särskilt grafik och chipset) och BIOS. Kör Windows minnesdiagnostik (skriv mdsched i Start). Felkoden finns i Loggboken › Windows-loggar › System (källa BugCheck)."));
        else if (s.BlueScreens == 0 && s.UnexpectedShutdowns == 0)
            f.Add(new(Severity.Good, cat, "Stabil dator", $"Inga blåskärmar eller oväntade avstängningar senaste {StabilityData.Days} dagarna."));

        // Kernel-Power 41 loggas även efter en blåskärm – räkna bara de övriga.
        var other = (s.UnexpectedShutdowns ?? 0) - (s.BlueScreens ?? 0);
        if (other >= 2)
            f.Add(new(Severity.Info, cat, $"Datorn har stängts av oväntat {other} gånger",
                $"Senaste {StabilityData.Days} dagarna startade Windows om utan att ha stängts av korrekt, senast {Format.DateAndTime(s.LastUnexpectedShutdown)}.",
                "Det kan bero på strömavbrott, att datorn stängts av med strömknappen eller att den hängt sig. Händer det av sig själv kan det vara överhettning eller nätaggregatet."));

        var broken = s.ProblemDevices.Where(d => !d.IsDisabledByUser).ToList();
        if (broken.Count > 0)
        {
            var names = string.Join(", ", broken.Take(4).Select(d => $"{d.Name} ({d.Problem.ToLowerInvariant()})"));
            if (broken.Count > 4) names += $" och {broken.Count - 4} till";
            f.Add(new(Severity.Warning, cat,
                broken.Count == 1 ? "En enhet fungerar inte som den ska" : $"{broken.Count} enheter fungerar inte som de ska",
                $"Enhetshanteraren visar problem med: {names}.",
                "Öppna Enhetshanteraren (högerklicka på Start). Enheter med gul triangel behöver oftast en drivrutin från tillverkaren eller från Windows Update › Avancerade alternativ › Valfria uppdateringar."));
        }
    }

    private static void Network(RawData r, List<Finding> f)
    {
        const string cat = "Nätverk";
        var primary = r.Network.FirstOrDefault(n => n.Gateway.Length > 0);
        if (primary is null) return;

        if (!primary.IsWireless && primary.Speed is > 0 and <= 100_000_000)
            f.Add(new(Severity.Info, cat, "Nätverkskabeln går i 100 Mbit/s",
                $"\"{primary.Name}\" är ansluten med {Format.LinkSpeed(primary.Speed)}. Det begränsar internet över 100 Mbit/s.",
                "Byt till en Cat5e/Cat6-kabel och kontrollera att routern/switchen stöder gigabit."));
    }
}
