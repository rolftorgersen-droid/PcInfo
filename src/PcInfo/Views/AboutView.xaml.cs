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
