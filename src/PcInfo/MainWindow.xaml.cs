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
        ReportStore.Failed += OnReportFailed;

        Loaded += async (_, _) =>
        {
            // Sätt ikonen en gång till när fönstret visas, ifall WPF har skrivit över den.
            Infrastructure.TaskbarIcon.Apply(this);
            await ReportStore.RefreshAsync();
        };
        Navigate("overview");
        StartUpdateChecks();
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

    private void OnReportFailed(string message)
    {
        var text = ReportStore.Current is null
            ? "Informationen om datorn kunde inte samlas in."
            : "Informationen kunde inte uppdateras. Den förra insamlingen visas fortfarande.";
        var answer = MessageBox.Show(this, $"{text}\n\n{message}\n\nVill du försöka igen?",
            AppInfo.Name, MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer == MessageBoxResult.Yes)
            Dispatcher.BeginInvoke(() => _ = ReportStore.RefreshAsync());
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
        if (App.IsSoftTheme && view is FrameworkElement fe) Infrastructure.SoftMotion.FadeIn(fe);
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

    // ----- Uppdateringar (samma lösning som i CaptureScreen och Looper2) -----

    private readonly System.Windows.Threading.DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromHours(12) };
    private UpdateInfo? _update;
    private bool _installing;

    private void StartUpdateChecks()
    {
        Updater.RemoveDownloads();
        _updateTimer.Tick += (_, _) => _ = CheckForUpdateAsync(manual: false);
        _updateTimer.Start();
        // Lite efter starten, så att insamlingen hinner bli klar först.
        var first = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        first.Tick += (_, _) =>
        {
            first.Stop();
            _ = CheckForUpdateAsync(manual: false);
        };
        first.Start();
    }

    /// <summary>
    /// Letar efter en ny version. Automatiskt: tyst om inget hittas eller något går fel, och visar bara
    /// en rad överst i fönstret. Manuellt: returnerar ett svar att visa.
    /// </summary>
    public async Task<string> CheckForUpdateAsync(bool manual)
    {
        var settings = AppSettings.Current;
        if (!manual && !settings.CheckForUpdates) return "";
        if (_installing) return "En uppdatering installeras redan.";
        try
        {
            var info = await Updater.CheckAsync();
            if (info is null) return $"Du har den senaste versionen ({AppInfo.Version}).";
            if (!manual && info.Version == settings.SkippedVersion) return "";
            _update = info;
            UpdateHeading.Text = $"Ny version av PcInfo: {info.Version}  (du har {AppInfo.Version})";
            var firstLine = info.Notes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault(l => !l.StartsWith('#')) ?? "";
            UpdateText.Text = firstLine.Length > 0
                ? firstLine.TrimStart('-', ' ').Replace("**", "")
                : "Installeras på någon minut. Inställningarna finns kvar.";
            UpdateButtons.IsEnabled = true;
            UpdateProgress.Visibility = Visibility.Collapsed;
            UpdateBar.Visibility = Visibility.Visible;
            return $"Version {info.Version} finns. Klicka på Installera nu överst i fönstret.";
        }
        catch (Exception ex)
        {
            return "Det gick inte att leta efter uppdateringar just nu.\n" + ex.Message;
        }
    }

    private async void UpdateInstall_Click(object sender, RoutedEventArgs e)
    {
        if (_update is not { } info || _installing) return;
        var msg = $"PcInfo {info.Version} laddas ner och installeras. Programmet stängs en kort stund och startar sedan igen.\n\n" +
                  "Inställningarna finns kvar. Sparade rapporter påverkas inte.\n\nVill du fortsätta?";
        if (MessageBox.Show(this, msg, AppInfo.Name, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        _installing = true;
        UpdateButtons.IsEnabled = false;
        UpdateProgress.Value = 0;
        UpdateProgress.Visibility = Visibility.Visible;
        UpdateText.Text = $"Laddar ner PcInfo {info.Version} …";
        try
        {
            var file = await Updater.DownloadAsync(info, new Progress<(double Fraction, string Text)>(p =>
            {
                UpdateProgress.Value = p.Fraction;
                UpdateText.Text = p.Text;
            }), CancellationToken.None);

            UpdateText.Text = "Installerar … programmet startar igen om en stund.";
            Updater.InstallAndExit(file);
        }
        catch (Exception ex)
        {
            _installing = false;
            UpdateButtons.IsEnabled = true;
            UpdateProgress.Visibility = Visibility.Collapsed;
            UpdateText.Text = "Uppdateringen misslyckades.";
            MessageBox.Show(this, "Uppdateringen kunde inte laddas ner eller installeras.\n\n" + ex.Message, AppInfo.Name,
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UpdateNotes_Click(object sender, RoutedEventArgs e) =>
        Infrastructure.Ui.OpenFile(_update?.PageUrl is { Length: > 0 } url ? url : AppInfo.DownloadPage);

    private void UpdateLater_Click(object sender, RoutedEventArgs e) => UpdateBar.Visibility = Visibility.Collapsed;

    private void UpdateSkip_Click(object sender, RoutedEventArgs e)
    {
        if (_update is not null)
        {
            AppSettings.Current.SkippedVersion = _update.Version;
            AppSettings.Current.Save();
        }
        UpdateBar.Visibility = Visibility.Collapsed;
    }

    // ----- Titelrad i temats färg i Windows 10 (20H1+) och Windows 11 -----

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private void UseDarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (App.IsSoftTheme)
            {
                // Ljus titelrad i samma ton som bakgrunden (#F4F2FB)
                int off = 0;
                if (DwmSetWindowAttribute(hwnd, 20, ref off, sizeof(int)) != 0)
                    DwmSetWindowAttribute(hwnd, 19, ref off, sizeof(int));
                int light = 0x00FBF2F4; // COLORREF (0x00BBGGRR) = #F4F2FB
                DwmSetWindowAttribute(hwnd, 35, ref light, sizeof(int));
                return;
            }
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
