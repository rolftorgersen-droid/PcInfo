using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using PcInfo.Models;
using PcInfo.Services;
using PcInfo.Views;

namespace PcInfo;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, FrameworkElement> _views = [];
    private readonly Dictionary<string, RadioButton> _nav = [];

    public MainWindow()
    {
        InitializeComponent();

        Title = $"{AppInfo.Name} {AppInfo.DisplayVersion}";
        VersionBadge.Text = AppInfo.DisplayVersion;
        VersionText.Text = AppInfo.Version;
        BuildText.Text = $"Byggd {AppInfo.BuildDate:yyyy-MM-dd}";

        foreach (var rb in FindNavButtons(this)) if (rb.Tag is string key) _nav[key] = rb;

        SourceInitialized += (_, _) =>
        {
            UseDarkTitleBar();
            Infrastructure.TaskbarIcon.Apply(this);
        };

        ReportStore.BusyChanged += OnBusyChanged;
        ReportStore.Changed += OnReportChanged;

        Loaded += async (_, _) =>
        {
            // Sätt ikonen en gång till när fönstret visas, ifall WPF har skrivit över den.
            Infrastructure.TaskbarIcon.Apply(this);
            await ReportStore.RefreshAsync();
        };
        Navigate("overview");
    }

    /// <summary>Byter flik, t.ex. när man klickar på ett kort på översikten.</summary>
    public void NavigateTo(string key)
    {
        if (_nav.TryGetValue(key, out var rb)) rb.IsChecked = true;
        else Navigate(key);
    }

    private void OnBusyChanged(bool busy, string text)
    {
        BusyOverlay.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        if (text.Length > 0) BusyText.Text = text;
    }

    private void OnReportChanged()
    {
        if (ReportStore.Current is not { } r) return;
        NavBattery.Visibility = r.Raw.Battery.Present ? Visibility.Visible : Visibility.Collapsed;

        var problems = r.Count(Severity.Critical) + r.Count(Severity.Warning);
        FindingsBadge.Visibility = problems > 0 ? Visibility.Visible : Visibility.Collapsed;
        FindingsBadgeText.Text = problems.ToString();
        FindingsBadge.Background = Infrastructure.Ui.SeverityBrush(r.Count(Severity.Critical) > 0 ? Severity.Critical : Severity.Warning);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        // Checked kan avfyras under InitializeComponent innan Host finns.
        if (Host is null) return;
        if (sender is RadioButton { Tag: string key }) Navigate(key);
    }

    private void VersionCard_Click(object sender, MouseButtonEventArgs e) => NavAbout.IsChecked = true;

    private void Navigate(string key)
    {
        if (!_views.TryGetValue(key, out var view))
        {
            view = key switch
            {
                "overview" => new OverviewView(),
                "findings" => new FindingsView(),
                "report" => new ReportView(),
                "about" => new AboutView(),
                _ => new SectionView(key),
            };
            _views[key] = view;
        }
        Host.Content = view;
    }

    private static IEnumerable<RadioButton> FindNavButtons(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is RadioButton rb) yield return rb;
            if (child is DependencyObject d)
                foreach (var x in FindNavButtons(d)) yield return x;
        }
    }

    // ----- Mörk titelrad i Windows 10 (20H1+) och Windows 11 -----

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private void UseDarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int on = 1;
            if (DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref on, sizeof(int)); // äldre Windows 10
            int caption = 0x0020100B; // COLORREF (0x00BBGGRR) = #0B1020, samma som bakgrunden
            DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int)); // Windows 11: titelradsfärg
        }
        catch
        {
            // Ingen fara – standardtitelrad används.
        }
    }
}
