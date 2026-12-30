using System.Diagnostics.Eventing.Reader;
using PcInfo.Infrastructure;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>
/// Läser hur stabil datorn är: blåskärmar och oväntade avstängningar i systemloggen samt
/// enheter som Enhetshanteraren visar med problem. Fungerar utan administratörsrättigheter.
/// </summary>
public static class StabilityCollector
{
    public static StabilityData Collect()
    {
        var s = new StabilityData();
        ReadProblemDevices(s);
        ReadCrashes(s);
        return s;
    }

    private static void ReadProblemDevices(StabilityData s)
    {
        foreach (var o in Wmi.Query("SELECT Name, PNPClass, ConfigManagerErrorCode, Present FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
        {
            var code = Wmi.Int(o, "ConfigManagerErrorCode");
            // 45 = enheten är inte ansluten just nu (t.ex. ett USB-minne som suttit i tidigare).
            if (code == 45 || Wmi.Bool(o, "Present") == false) continue;

            var name = Wmi.Str(o, "Name");
            var cls = Wmi.Str(o, "PNPClass");
            s.ProblemDevices.Add(new ProblemDevice
            {
                Name = name.Length > 0 ? name : cls.Length > 0 ? L.T($"Okänd enhet ({cls})", $"Unknown device ({cls})") : L.T("Okänd enhet", "Unknown device"),
                DeviceClass = cls,
                Code = code,
                Problem = ProblemText(code),
            });
        }
    }

    /// <summary>Enhetshanterarens felkoder i klartext.</summary>
    private static string ProblemText(int code) => code switch
    {
        1 => L.T("Är inte korrekt konfigurerad", "Not configured correctly"),
        3 => L.T("Drivrutinen kan vara skadad", "The driver may be corrupted"),
        10 => L.T("Kan inte starta", "Cannot start"),
        12 => L.T("Hittar inte tillräckligt med lediga resurser", "Cannot find enough free resources"),
        14 => L.T("Fungerar först efter omstart", "Will not work until you restart"),
        18 => L.T("Drivrutinen behöver installeras om", "The driver needs to be reinstalled"),
        19 => L.T("Fel i registret", "Registry error"),
        21 => L.T("Håller på att tas bort av Windows", "Being removed by Windows"),
        22 => L.T("Inaktiverad", "Disabled"),
        24 => L.T("Saknas eller fungerar inte", "Missing or not working"),
        28 => L.T("Drivrutin saknas", "Driver missing"),
        31 => L.T("Fungerar inte korrekt", "Not working correctly"),
        32 => L.T("Drivrutinen är inaktiverad", "The driver is disabled"),
        39 => L.T("Drivrutinen kan inte läsas in", "The driver cannot be loaded"),
        43 => L.T("Stoppad efter att ha rapporterat fel", "Stopped after reporting problems"),
        48 => L.T("Drivrutinen är blockerad", "The driver is blocked"),
        52 => L.T("Drivrutinens signatur kan inte verifieras", "The driver's signature cannot be verified"),
        _ => L.T($"Felkod {code}", $"Error code {code}"),
    };

    private static void ReadCrashes(StabilityData s)
    {
        // Kernel-Power 41 = datorn startade om utan att stängas av korrekt (blåskärm, strömavbrott, strömknappen).
        // WER-SystemErrorReporting 1001 = blåskärm (BugCheck).
        long ms = StabilityData.Days * 24L * 60 * 60 * 1000;
        var xpath =
            "*[System[((Provider[@Name='Microsoft-Windows-Kernel-Power'] and EventID=41) or " +
            "(Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and EventID=1001)) and " +
            $"TimeCreated[timediff(@SystemTime) <= {ms}]]]";
        try
        {
            var query = new EventLogQuery("System", PathType.LogName, xpath) { ReverseDirection = true };
            using var reader = new EventLogReader(query);
            int bsod = 0, unexpected = 0;
            for (var e = reader.ReadEvent(); e is not null; e = reader.ReadEvent())
            {
                using (e)
                {
                    if (e.Id == 1001)
                    {
                        bsod++;
                        s.LastBlueScreen ??= e.TimeCreated;
                    }
                    else if (e.Id == 41)
                    {
                        unexpected++;
                        s.LastUnexpectedShutdown ??= e.TimeCreated;
                    }
                }
            }
            s.BlueScreens = bsod;
            s.UnexpectedShutdowns = unexpected;
        }
        catch
        {
            // Loggen kunde inte läsas – lämnas som okänt.
        }
    }
}
