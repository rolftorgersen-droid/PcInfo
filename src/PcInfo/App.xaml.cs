using System.Windows;
using System.Windows.Threading;

namespace PcInfo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show($"Ett oväntat fel inträffade:\n\n{e.Exception.Message}",
            $"{AppInfo.Name} {AppInfo.DisplayVersion}", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
