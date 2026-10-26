using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using PcInfo.Models;

namespace PcInfo.Infrastructure;

/// <summary>Hjälpmetoder för gränssnittet: färger per allvarlighetsgrad, öppna filer, starta som admin.</summary>
public static class Ui
{
    public static Brush Res(string key) =>
        Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;

    public static Brush SeverityBrush(Severity s) => s switch
    {
        Severity.Good => Res("GoodBrush"),
        Severity.Info => Res("InfoBrush"),
        Severity.Warning => Res("WarnBrush"),
        Severity.Critical => Res("BadBrush"),
        _ => Res("MutedBrush"),
    };

    public static Brush SeveritySoftBrush(Severity s) => s switch
    {
        Severity.Good => Res("GoodSoftBrush"),
        Severity.Info => Res("InfoSoftBrush"),
        Severity.Warning => Res("WarnSoftBrush"),
        Severity.Critical => Res("BadSoftBrush"),
        _ => Res("Surface2Brush"),
    };

    public static Brush ScoreBrush(int score) =>
        score >= 75 ? Res("GoodBrush") : score >= 50 ? Res("WarnBrush") : Res("BadBrush");

    public static Brush UsageBrush(double percent) =>
        percent >= 90 ? Res("BadBrush") : percent >= 80 ? Res("WarnBrush") : Res("AccentGradient");

    public static void OpenFile(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch
        {
            // Inget program kunde öppna filen.
        }
    }

    public static void ShowInFolder(string path)
    {
        try
        {
            Process.Start("explorer.exe", $"/select,\"{path}\"");
        }
        catch
        {
            // ignoreras
        }
    }

    /// <summary>Startar om programmet med administratörsrättigheter (UAC-fråga visas).</summary>
    public static void RestartAsAdmin()
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe)) return;
        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" });
            Application.Current.Shutdown();
        }
        catch
        {
            // Användaren tryckte Nej i UAC-dialogen.
        }
    }
}
