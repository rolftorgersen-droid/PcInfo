using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PcInfo.Export;
using PcInfo.Infrastructure;
using PcInfo.Models;
using PcInfo.Services;

namespace PcInfo.Views;

public partial class OverviewView : UserControl
{
    public sealed record SummaryVm(string Key, string Icon, string Label, string Value, string Sub);

    /// <summary>En rad i "Sedan förra kontrollen".</summary>
    public sealed record ChangeVm(string Icon, string Text, System.Windows.Media.Brush Brush);

    public OverviewView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ReportStore.Changed -= Render;
            ReportStore.Changed += Render;
            Render();
        };
        Unloaded += (_, _) => ReportStore.Changed -= Render;
    }

    private void Render()
    {
        if (ReportStore.Current is not { } r) return;

        SubtitleText.Text = $"{r.ComputerName} · insamlat {Format.DateAndTime(r.Created)}";
        Ring.Value = r.Score;
        Ring.RingBrush = Ui.ScoreBrush(r.Score);
        GradeText.Text = r.Grade;
        CritCount.Text = r.Count(Severity.Critical).ToString();
        WarnCount.Text = r.Count(Severity.Warning).ToString();
        InfoCount.Text = r.Count(Severity.Info).ToString();
        GoodCount.Text = r.Count(Severity.Good).ToString();
        AdminCard.Visibility = r.Raw.Security.IsAdmin ? Visibility.Collapsed : Visibility.Visible;

        SummaryCards.ItemsSource = r.Summary.Select(s => new SummaryVm(s.Key, IconFor(s.Label), s.Label, s.Value, s.Sub)).ToList();

        RenderComparison(ReportStore.Comparison);

        var top = r.Findings.Where(f => f.Severity != Severity.Good).Take(5).Select(FindingsView.FindingVm.From).ToList();
        TopFindings.ItemsSource = top;
        NoProblems.Visibility = top.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>"Sedan förra kontrollen (12 dec 14:03): betyg 72 → 81" och vad som åtgärdats eller tillkommit.</summary>
    private void RenderComparison(ReportComparison? c)
    {
        if (c is null)
        {
            CompareCard.Visibility = Visibility.Collapsed;
            return;
        }

        CompareCard.Visibility = Visibility.Visible;
        CompareTitle.Text = $"Sedan förra kontrollen ({Format.DateAndTime(c.PreviousDate)})";
        CompareScore.Text = c.Change == 0 ? $"Betyg {c.Score} (oförändrat)" : $"Betyg {c.PreviousScore} → {c.Score} ({c.Change:+0;-0})";
        CompareScore.Foreground = (System.Windows.Media.Brush)FindResource(c.Change > 0 ? "GoodBrush" : c.Change < 0 ? "BadBrush" : "MutedBrush");

        var good = (System.Windows.Media.Brush)FindResource("GoodBrush");
        var warn = (System.Windows.Media.Brush)FindResource("WarnBrush");
        var muted = (System.Windows.Media.Brush)FindResource("MutedBrush");
        var rows = new List<ChangeVm>();
        rows.AddRange(c.Fixed.Select(f => new ChangeVm("\uE73E", $"Åtgärdat: {f.Title}", good)));
        rows.AddRange(c.New.Select(f => new ChangeVm("\uE7BA", $"Nytt: {f.Title}", warn)));
        if (rows.Count == 0)
            rows.Add(new ChangeVm("\uE946", c.NoChanges ? "Inga ändringar – samma resultat som förra gången." : "Inga problem har åtgärdats eller tillkommit.", muted));
        CompareList.ItemsSource = rows;
    }

    private static string IconFor(string label) => label switch
    {
        "Dator" => "",
        "Windows" => "",
        "Processor" => "",
        "Grafik" => "",
        "Minne" => "",
        "Lagring" => "",
        _ => "",
    };

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        RefreshButton.IsEnabled = false;
        try
        {
            await ReportStore.RefreshAsync();
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    private async void SavePdf_Click(object sender, RoutedEventArgs e) => await ExportActions.SaveAsync(ExportFormat.Pdf);

    private async void SaveWord_Click(object sender, RoutedEventArgs e) => await ExportActions.SaveAsync(ExportFormat.Word);

    private void Admin_Click(object sender, RoutedEventArgs e) => Ui.RestartAsAdmin();

    private void Findings_Click(object sender, RoutedEventArgs e) => Go("findings");

    private void FindingsCard_Click(object sender, MouseButtonEventArgs e) => Go("findings");

    private void Summary_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string key }) Go(key);
    }

    private static void Go(string key) => (Application.Current.MainWindow as MainWindow)?.NavigateTo(key);
}
