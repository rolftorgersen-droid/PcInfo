using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using PcInfo.Services;

namespace PcInfo.Views;

public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
        VersionText.Text = $"Version {AppInfo.Version}";
        BuildText.Text = L.T($"Byggd {AppInfo.BuildDate:yyyy-MM-dd HH:mm}", $"Built {AppInfo.BuildDate:yyyy-MM-dd HH:mm}");
        DescriptionText.Text = AppInfo.Description;
        RuntimeText.Text = L.T($"Körs på {AppInfo.Runtime}", $"Running on {AppInfo.Runtime}");
        CopyrightText.Text = AppInfo.Copyright;
        PageLink.NavigateUri = new Uri(AppInfo.DownloadPage);
        UpdatesBox.IsChecked = AppSettings.Current.CheckForUpdates;

        // Det valda utseendet visas som en ifylld knapp
        var selected = App.IsSoftTheme ? SoftThemeButton : DarkThemeButton;
        selected.Style = (Style)FindResource("PrimaryButton");
        (L.IsEnglish ? EnglishButton : SwedishButton).Style = selected.Style;
    }

    private void ThemeSoft_Click(object sender, RoutedEventArgs e) => ChangeTheme("soft");
    private void ThemeDark_Click(object sender, RoutedEventArgs e) => ChangeTheme("dark");

    /// <summary>Sparar valt tema och startar om programmet, eftersom temat läses in vid start.</summary>
    private static void ChangeTheme(string theme)
    {
        if ((theme == "soft") == App.IsSoftTheme) return;
        var answer = MessageBox.Show(L.T("PcInfo behöver starta om för att byta utseende. Starta om nu?", "PcInfo needs to restart to change its appearance. Restart now?"),
            AppInfo.Name, MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        AppSettings.Current.Theme = theme;
        Restart(L.T("Starta PcInfo igen för att se det nya utseendet.", "Start PcInfo again to see the new appearance."));
    }

    private void Swedish_Click(object sender, RoutedEventArgs e) => ChangeLanguage(L.Swedish);
    private void English_Click(object sender, RoutedEventArgs e) => ChangeLanguage(L.English);

    /// <summary>Sparar valt språk och startar om programmet, eftersom språket läses in vid start.</summary>
    private static void ChangeLanguage(string language)
    {
        if (language == L.Language) return;
        // Frågan ställs på båda språken: den som byter kanske inte förstår det nuvarande.
        var answer = MessageBox.Show(
            "PcInfo behöver starta om för att byta språk. Starta om nu?\n\nPcInfo needs to restart to change the language. Restart now?",
            AppInfo.Name, MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        AppSettings.Current.Language = language;
        Restart("Starta PcInfo igen för att byta språk.\n\nStart PcInfo again to change the language.");
    }

    /// <summary>Sparar inställningarna och startar om. Går det inte visas <paramref name="manualText"/>.</summary>
    private static void Restart(string manualText)
    {
        AppSettings.Current.Save();
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
                Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            Application.Current.Shutdown();
        }
        catch
        {
            MessageBox.Show(manualText, AppInfo.Name);
        }
    }

    private void UpdatesBox_Changed(object sender, RoutedEventArgs e)
    {
        var on = UpdatesBox.IsChecked == true;
        if (AppSettings.Current.CheckForUpdates == on) return;
        AppSettings.Current.CheckForUpdates = on;
        AppSettings.Current.Save();
    }

    private async void CheckNow_Click(object sender, RoutedEventArgs e)
    {
        if (Application.Current.MainWindow is not MainWindow main) return;
        CheckNowButton.IsEnabled = false;
        UpdateResult.Visibility = Visibility.Visible;
        UpdateResult.Text = L.T("Letar efter en ny version …", "Checking for a new version …");
        try
        {
            UpdateResult.Text = await main.CheckForUpdateAsync(manual: true);
        }
        finally
        {
            CheckNowButton.IsEnabled = true;
        }
    }

    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Ingen webbläsare kunde startas.
        }
        e.Handled = true;
    }
}
