using System.Text.Json;
using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>Det som sparas om en kontroll: betyg och rubrikerna på det som hittades.</summary>
public sealed record SavedFinding(Severity Severity, string Category, string Title);

public sealed record ReportSnapshot(DateTime Date, string Computer, int Score, string Grade, List<SavedFinding> Findings,
    string Language = L.Swedish);

/// <summary>Skillnaden mot förra kontrollen.</summary>
public sealed record ReportComparison(DateTime PreviousDate, int PreviousScore, int Score,
    List<SavedFinding> Fixed, List<SavedFinding> New)
{
    public int Change => Score - PreviousScore;
    public bool NoChanges => Fixed.Count == 0 && New.Count == 0 && Change == 0;
}

/// <summary>
/// "Jämför med förra gången": varje kontroll sparas kort (betyg och rubriker – inga personliga uppgifter)
/// i %LocalAppData%\PcInfo\kontroller.json, högst 30 per dator. När en ny rapport görs jämförs den med
/// den senaste kontrollen som är minst en timme gammal, så att två tryck på Uppdatera i rad inte jämförs med varandra.
/// </summary>
public static class ReportHistory
{
    private const int MaxPerComputer = 30;
    private static readonly TimeSpan MinGap = TimeSpan.FromHours(1);
    private static string FilePath => Path.Combine(AppInfo.DataFolder, "kontroller.json");

    /// <summary>
    /// Jämför med förra kontrollen och sparar den nya. Null första gången på en dator och på ett språk:
    /// rubrikerna jämförs som text, så kontroller på olika språk går inte att jämföra med varandra.
    /// </summary>
    public static ReportComparison? CompareAndSave(PcReport report)
    {
        var all = Load();
        var now = report.Created;
        var mine = all.Where(s => s.Computer == report.ComputerName && s.Language == L.Language).OrderBy(s => s.Date).ToList();
        var previous = mine.LastOrDefault(s => now - s.Date >= MinGap);

        var current = report.Findings.Select(f => new SavedFinding(f.Severity, f.Category, f.Title)).ToList();
        ReportComparison? result = null;
        if (previous is not null)
        {
            static IEnumerable<SavedFinding> Problems(IEnumerable<SavedFinding> l) => l.Where(f => f.Severity != Severity.Good);
            var before = Problems(previous.Findings).Select(f => f.Title).ToHashSet();
            var after = Problems(current).Select(f => f.Title).ToHashSet();
            result = new ReportComparison(previous.Date, previous.Score, report.Score,
                Problems(previous.Findings).Where(f => !after.Contains(f.Title)).ToList(),
                Problems(current).Where(f => !before.Contains(f.Title)).ToList());
        }

        // Den senaste kontrollen inom en timme ersätts, annars läggs en ny till.
        var snapshot = new ReportSnapshot(now, report.ComputerName, report.Score, report.Grade, current, L.Language);
        if (mine.LastOrDefault() is { } last && now - last.Date < MinGap) all.Remove(last);
        all.Add(snapshot);
        var excess = all.Where(s => s.Computer == report.ComputerName).OrderBy(s => s.Date).SkipLast(MaxPerComputer).ToList();
        foreach (var old in excess) all.Remove(old);
        Save(all);
        return result;
    }

    private static List<ReportSnapshot> Load()
    {
        try
        {
            return File.Exists(FilePath) ? JsonSerializer.Deserialize<List<ReportSnapshot>>(File.ReadAllText(FilePath)) ?? [] : [];
        }
        catch (Exception)
        {
            return []; // trasig fil: börja om
        }
    }

    private static void Save(List<ReportSnapshot> all)
    {
        try
        {
            Directory.CreateDirectory(AppInfo.DataFolder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(all));
        }
        catch (Exception)
        {
            // Jämförelsen är inte kritisk.
        }
    }
}
