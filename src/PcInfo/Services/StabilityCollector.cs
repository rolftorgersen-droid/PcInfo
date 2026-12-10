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
                Name = name.Length > 0 ? name : cls.Length > 0 ? $"Okänd enhet ({cls})" : "Okänd enhet",
                DeviceClass = cls,
                Code = code,
                Problem = ProblemText(code),
            });
        }
    }

    /// <summary>Enhetshanterarens felkoder i klartext.</summary>
    private static string ProblemText(int code) => code switch
    {
        1 => "Är inte korrekt konfigurerad",
        3 => "Drivrutinen kan vara skadad",
        10 => "Kan inte starta",
        12 => "Hittar inte tillräckligt med lediga resurser",
        14 => "Fungerar först efter omstart",
        18 => "Drivrutinen behöver installeras om",
        19 => "Fel i registret",
        21 => "Håller på att tas bort av Windows",
        22 => "Inaktiverad",
        24 => "Saknas eller fungerar inte",
        28 => "Drivrutin saknas",
        31 => "Fungerar inte korrekt",
        32 => "Drivrutinen är inaktiverad",
        39 => "Drivrutinen kan inte läsas in",
        43 => "Stoppad efter att ha rapporterat fel",
        48 => "Drivrutinen är blockerad",
        52 => "Drivrutinens signatur kan inte verifieras",
        _ => $"Felkod {code}",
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
