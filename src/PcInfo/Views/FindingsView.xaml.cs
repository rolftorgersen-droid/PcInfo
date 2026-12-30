using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PcInfo.Infrastructure;
using PcInfo.Models;
using PcInfo.Services;

namespace PcInfo.Views;

public partial class FindingsView : UserControl
{
    public sealed record FindingVm(
        Severity Severity, string SeverityText, string Category, string Title,
        string Detail, Visibility DetailVisibility, string Tip, Visibility TipVisibility,
        Brush Brush, Brush SoftBrush, FindingAction? Action)
    {
        public Visibility ActionVisibility => Action is null ? Visibility.Collapsed : Visibility.Visible;
        public string ActionText => Action?.Text ?? "";

        public static FindingVm From(Finding f) => new(
            f.Severity, Format.SeverityText(f.Severity), f.Category, f.Title,
            f.Detail, f.Detail.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
            f.Tip, f.Tip.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
            Ui.SeverityBrush(f.Severity), Ui.SeveritySoftBrush(f.Severity), FindingActions.For(f));
    }

    /// <summary>Knappen på ett tips: öppnar rätt inställning i Windows.</summary>
    private void Action_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: FindingVm { Action: { } a } }) return;
        if (!FindingActions.Open(a.Target))
            MessageBox.Show(Window.GetWindow(this), L.T($"Windows kunde inte öppna {a.Text.Replace("Öppna ", "")} på den här datorn.", $"Windows could not open {a.Text.Replace("Open ", "")} on this computer."), "PcInfo",
                MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public FindingsView()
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

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Render();
    }

    private void Render()
    {
        var findings = ReportStore.Current?.Findings ?? [];
        var items = findings.Where(f => f.Severity switch
        {
            Severity.Critical => ShowCritical.IsChecked == true,
            Severity.Warning => ShowWarning.IsChecked == true,
            Severity.Info => ShowInfo.IsChecked == true,
            _ => ShowGood.IsChecked == true,
        }).Select(FindingVm.From).ToList();

        FindingList.ItemsSource = items;
        EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
