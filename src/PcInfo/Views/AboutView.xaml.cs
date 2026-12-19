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
        BuildText.Text = $"Byggd {AppInfo.BuildDate:yyyy-MM-dd HH:mm}";
        DescriptionText.Text = AppInfo.Description;
        RuntimeText.Text = $"Körs på {AppInfo.Runtime}";
        CopyrightText.Text = AppInfo.Copyright;
        UpdatesBox.IsChecked = AppSettings.Current.CheckForUpdates;

        // Det valda utseendet visas som en ifylld knapp
        var selected = App.IsSoftTheme ? SoftThemeButton : DarkThemeButton;
        selected.Style = (Style)FindResource("PrimaryButton");
    }

    private void ThemeSoft_Click(object sender, RoutedEventArgs e) => ChangeTheme("soft");
    private void ThemeDark_Click(object sender, RoutedEventArgs e) => ChangeTheme("dark");

    /// <summary>Sparar valt tema och startar om programmet, eftersom temat läses in vid start.</summary>
    private static void ChangeTheme(string theme)
    {
        if ((theme == "soft") == App.IsSoftTheme) return;
        var answer = MessageBox.Show("PcInfo behöver starta om för att byta utseende. Starta om nu?",
            AppInfo.Name, MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        AppSettings.Current.Theme = theme;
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
            MessageBox.Show("Starta PcInfo igen för att se det nya utseendet.", AppInfo.Name);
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
        UpdateResult.Text = "Letar efter en ny version …";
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
