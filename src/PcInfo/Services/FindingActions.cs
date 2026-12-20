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
        ("Windows 10 får inte", "Öppna Windows Update", "ms-settings:windowsupdate"),
        ("Windows 11-versionen", "Öppna Windows Update", "ms-settings:windowsupdate"),
        ("slutet av sin support", "Öppna Windows Update", "ms-settings:windowsupdate"),
        ("inte aktiverat", "Öppna Aktivering", "ms-settings:activation"),
        ("Inga uppdateringar", "Öppna Windows Update", "ms-settings:windowsupdate"),
        ("Windows Update kan ligga efter", "Öppna Windows Update", "ms-settings:windowsupdate"),
        ("Omstart krävs", "Öppna Windows Update", "ms-settings:windowsupdate"),
        ("startar automatiskt", "Öppna Autostart", "ms-settings:startupapps"),
        ("Energisparläge", "Öppna Energi", "ms-settings:powersleep"),
        ("Hög processorbelastning", "Öppna Aktivitetshanteraren", "taskmgr.exe"),
        ("Minnet är nästan fullt", "Öppna Aktivitetshanteraren", "taskmgr.exe"),
        ("är nästan full", "Öppna Lagring", "ms-settings:storagesense"),
        ("börjar bli full", "Öppna Lagring", "ms-settings:storagesense"),
        ("Liten systemdisk", "Öppna Lagring", "ms-settings:storagesense"),
        ("Grafikdrivrutin saknas", "Öppna Enhetshanteraren", "devmgmt.msc"),
        ("Gammal drivrutin", "Öppna valfria uppdateringar", "ms-settings:windowsupdate-optionalupdates"),
        ("virusskydd", "Öppna Windows säkerhet", "windowsdefender:"),
        ("Realtidsskyddet", "Öppna Windows säkerhet", "windowsdefender://threat"),
        ("Virusdefinitionerna", "Öppna Windows säkerhet", "windowsdefender://threat"),
        ("Brandväggen", "Öppna Brandvägg", "windowsdefender://network"),
        ("Användarkontokontroll", "Öppna UAC-inställningar", "useraccountcontrolsettings.exe"),
        ("Systemdisken är inte krypterad", "Öppna Enhetskryptering", "ms-settings:deviceencryption"),
        ("Minnesintegritet är avstängd", "Öppna Kärnisolering", "windowsdefender://coreisolation"),
        ("TPM", "Öppna Enhetssäkerhet", "windowsdefender://devicesecurity"),
        ("Secure Boot", "Öppna Enhetssäkerhet", "windowsdefender://devicesecurity"),
        ("Batteriet", "Öppna Batteri", "ms-settings:batterysaver"),
        ("blåskärm", "Öppna Tillförlitlighetsövervakaren", "perfmon.exe /rel"),
        ("stängts av oväntat", "Öppna Tillförlitlighetsövervakaren", "perfmon.exe /rel"),
        ("fungerar inte som de", "Öppna Enhetshanteraren", "devmgmt.msc"),
        ("fungerar inte som den", "Öppna Enhetshanteraren", "devmgmt.msc"),
        ("Nätverkskabeln", "Öppna Nätverk", "ms-settings:network-status"),
        ("rapporterar problem", "Öppna Diskhantering", "diskmgmt.msc"),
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
