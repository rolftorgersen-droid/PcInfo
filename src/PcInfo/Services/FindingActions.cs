using System.Diagnostics;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>En knapp som öppnar rätt ställe i Windows för ett tips, t.ex. "Öppna Windows Update".</summary>
public sealed record FindingAction(string Text, string Target);

/// <summary>
/// Kopplar analysens resultat till rätt inställning i Windows. Inställningssidorna öppnas med
/// ms-settings:-adresser (samma som Windows själv använder), verktyg som Enhetshanteraren med sina
/// .msc/.exe-namn. Inget ändras av PcInfo – knappen öppnar bara sidan där du själv kan åtgärda.
/// Nya regler i Analyzer.cs får en knapp genom att lägga till en rad här.
/// </summary>
public static class FindingActions
{
    // (ord i rubriken, knapptext, vad som öppnas). Det första som passar används.
    private static readonly (string Match, string Text, string Target)[] Rules =
    [
        (L.T("Windows 10 får inte", "Windows 10 no longer"), L.T("Öppna Windows Update", "Open Windows Update"), "ms-settings:windowsupdate"),
        (L.T("Windows 11-versionen", "This Windows 11 version"), L.T("Öppna Windows Update", "Open Windows Update"), "ms-settings:windowsupdate"),
        (L.T("slutet av sin support", "nearing the end of support"), L.T("Öppna Windows Update", "Open Windows Update"), "ms-settings:windowsupdate"),
        (L.T("inte aktiverat", "not activated"), L.T("Öppna Aktivering", "Open Activation"), "ms-settings:activation"),
        (L.T("Inga uppdateringar", "No updates"), L.T("Öppna Windows Update", "Open Windows Update"), "ms-settings:windowsupdate"),
        (L.T("Windows Update kan ligga efter", "Windows Update may be falling behind"), L.T("Öppna Windows Update", "Open Windows Update"), "ms-settings:windowsupdate"),
        (L.T("Omstart krävs", "Restart required"), L.T("Öppna Windows Update", "Open Windows Update"), "ms-settings:windowsupdate"),
        (L.T("startar automatiskt", "start automatically"), L.T("Öppna Autostart", "Open Startup apps"), "ms-settings:startupapps"),
        (L.T("Energisparläge", "Power saver"), L.T("Öppna Energi", "Open Power"), "ms-settings:powersleep"),
        (L.T("Hög processorbelastning", "High processor load"), L.T("Öppna Aktivitetshanteraren", "Open Task Manager"), "taskmgr.exe"),
        (L.T("Minnet är nästan fullt", "Memory is almost full"), L.T("Öppna Aktivitetshanteraren", "Open Task Manager"), "taskmgr.exe"),
        (L.T("är nästan full", "is almost full"), L.T("Öppna Lagring", "Open Storage"), "ms-settings:storagesense"),
        (L.T("börjar bli full", "is getting full"), L.T("Öppna Lagring", "Open Storage"), "ms-settings:storagesense"),
        (L.T("Liten systemdisk", "Small system disk"), L.T("Öppna Lagring", "Open Storage"), "ms-settings:storagesense"),
        (L.T("Grafikdrivrutin saknas", "Graphics driver missing"), L.T("Öppna Enhetshanteraren", "Open Device Manager"), "devmgmt.msc"),
        (L.T("Gammal drivrutin", "Old driver"), L.T("Öppna valfria uppdateringar", "Open Optional updates"), "ms-settings:windowsupdate-optionalupdates"),
        (L.T("virusskydd", "antivirus"), L.T("Öppna Windows säkerhet", "Open Windows Security"), "windowsdefender:"),
        (L.T("Realtidsskyddet", "Real-time protection"), L.T("Öppna Windows säkerhet", "Open Windows Security"), "windowsdefender://threat"),
        (L.T("Virusdefinitionerna", "Virus definitions"), L.T("Öppna Windows säkerhet", "Open Windows Security"), "windowsdefender://threat"),
        (L.T("Brandväggen", "The firewall"), L.T("Öppna Brandvägg", "Open Firewall"), "windowsdefender://network"),
        (L.T("Användarkontokontroll", "User Account Control"), L.T("Öppna UAC-inställningar", "Open UAC settings"), "useraccountcontrolsettings.exe"),
        (L.T("Systemdisken är inte krypterad", "The system disk is not encrypted"), L.T("Öppna Enhetskryptering", "Open Device encryption"), "ms-settings:deviceencryption"),
        (L.T("Minnesintegritet är avstängd", "Memory integrity is turned off"), L.T("Öppna Kärnisolering", "Open Core isolation"), "windowsdefender://coreisolation"),
        ("TPM", L.T("Öppna Enhetssäkerhet", "Open Device security"), "windowsdefender://devicesecurity"),
        ("Secure Boot", L.T("Öppna Enhetssäkerhet", "Open Device security"), "windowsdefender://devicesecurity"),
        (L.T("Batteriet", "The battery"), L.T("Öppna Batteri", "Open Battery"), "ms-settings:batterysaver"),
        (L.T("blåskärm", "blue screen"), L.T("Öppna Tillförlitlighetsövervakaren", "Open Reliability Monitor"), "perfmon.exe /rel"),
        (L.T("stängts av oväntat", "shut down unexpectedly"), L.T("Öppna Tillförlitlighetsövervakaren", "Open Reliability Monitor"), "perfmon.exe /rel"),
        (L.T("fungerar inte som de", "devices are not working"), L.T("Öppna Enhetshanteraren", "Open Device Manager"), "devmgmt.msc"),
        (L.T("fungerar inte som den", "device is not working"), L.T("Öppna Enhetshanteraren", "Open Device Manager"), "devmgmt.msc"),
        (L.T("Nätverkskabeln", "The network cable"), L.T("Öppna Nätverk", "Open Network"), "ms-settings:network-status"),
        (L.T("rapporterar problem", "reports problems"), L.T("Öppna Diskhantering", "Open Disk Management"), "diskmgmt.msc"),
    ];

    /// <summary>Knappen för ett resultat, eller null. Styrkor (Bra) får ingen knapp.</summary>
    public static FindingAction? For(Finding f)
    {
        if (f.Severity == Severity.Good) return null;
        foreach (var (match, text, target) in Rules)
            if (f.Title.Contains(match, StringComparison.OrdinalIgnoreCase))
                return new FindingAction(text, target);
        return null;
    }

    /// <summary>Öppnar sidan eller verktyget. Returnerar false om Windows inte kunde öppna det.</summary>
    public static bool Open(string target)
    {
        try
        {
            // "perfmon.exe /rel" – program med argument; annars en adress eller ett verktyg.
            var space = target.IndexOf(' ');
            var psi = space > 0 && target[..space].EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? new ProcessStartInfo(target[..space], target[(space + 1)..]) { UseShellExecute = true }
                : new ProcessStartInfo(target) { UseShellExecute = true };
            Process.Start(psi);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
