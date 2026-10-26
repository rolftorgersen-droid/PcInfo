using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Navigation;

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
