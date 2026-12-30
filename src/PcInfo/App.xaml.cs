using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using PcInfo.Services;

namespace PcInfo;

public partial class App : Application
{
    /// <summary>True när stilen "Mjuk" (ljus) används, annars det mörka temat.</summary>
    public static bool IsSoftTheme { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Namn som Windows översätter (t.ex. Windows-språket) visas på samma språk som programmet.
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = L.Culture;

        // Temat måste läggas in innan huvudfönstret skapas, eftersom vyerna använder StaticResource.
        IsSoftTheme = AppSettings.Current.Theme != "dark";
        var theme = IsSoftTheme ? "Themes/SoftTheme.xaml" : "Themes/Theme.xaml";
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/" + theme, UriKind.Absolute) });

        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(L.T($"Ett oväntat fel inträffade:\n\n{e.Exception.Message}", $"An unexpected error occurred:\n\n{e.Exception.Message}"),
            $"{AppInfo.Name} {AppInfo.DisplayVersion}", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
