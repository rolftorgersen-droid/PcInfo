using PcInfo.Models;

namespace PcInfo.Services;

/// <summary>Håller den senaste rapporten och meddelar vyerna när en ny finns.</summary>
public static class ReportStore
{
    private static Task? _running;

    public static PcReport? Current { get; private set; }

    /// <summary>Skillnaden mot förra kontrollen (null första gången).</summary>
    public static ReportComparison? Comparison { get; private set; }
    public static bool IsBusy => _running is { IsCompleted: false };

    /// <summary>Anropas på UI-tråden när en ny rapport finns.</summary>
    public static event Action? Changed;

    /// <summary>Anropas på UI-tråden när insamlingen startar/slutar eller rapporterar framsteg.</summary>
    public static event Action<bool, string>? BusyChanged;

    /// <summary>Anropas på UI-tråden om insamlingen misslyckades (med ett begripligt felmeddelande).</summary>
    public static event Action<string>? Failed;

    public static Task RefreshAsync()
    {
        if (IsBusy) return _running!;
        _running = RunAsync();
        return _running;
    }

    private static async Task RunAsync()
    {
        BusyChanged?.Invoke(true, L.T("Samlar in information…", "Collecting information…"));
        try
        {
            var progress = new Progress<string>(msg => BusyChanged?.Invoke(true, msg));
            Current = await ReportBuilder.CreateAsync(progress);
            var report = Current;
            Comparison = await Task.Run(() => ReportHistory.CompareAndSave(report));
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            // Visas för användaren med möjlighet att försöka igen – programmet ska aldrig bli hängande med en tom översikt.
            Failed?.Invoke(ex.Message);
        }
        finally
        {
            BusyChanged?.Invoke(false, "");
        }
    }
}
