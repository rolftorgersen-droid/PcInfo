using System.Reflection;

namespace PcInfo;

/// <summary>Versions- och produktinformation som läses från assemblyn (sätts i Directory.Build.props).</summary>
public static class AppInfo
{
    private static readonly Assembly Asm = typeof(AppInfo).Assembly;

    public static string Name => "PcInfo";

    public static string RepoUrl => "https://github.com/rolftorgersen-droid/PcInfo";

    /// <summary>Nedladdningssidan på rolfit.se, på samma språk som programmet.</summary>
    public static string DownloadPage => L.T("https://rolfit.se/program/pcinfo/", "https://rolfit.se/program/pcinfo/en.html");

    /// <summary>T.ex. "1.0.0" eller "1.1.0-beta".</summary>
    public static string Version { get; } = ReadVersion();

    public static string DisplayVersion => $"v{Version}";

    public static string Copyright =>
        Asm.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

    public static string Description => L.T(
        Asm.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description ?? "",
        "System information for Windows: collects details about the processor, graphics, memory, storage, Windows and security, finds weaknesses and suggests improvements. Reports can be saved as PDF and Word.");

    public static DateTime BuildDate { get; } = ReadBuildDate();

    public static string Runtime =>
        System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;

    /// <summary>%LocalAppData%\PcInfo – inställningar, ikonfil och nedladdade uppdateringar.</summary>
    public static string DataFolder
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    private static string ReadVersion()
    {
        var info = Asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            var plus = info.IndexOf('+');
            return plus >= 0 ? info[..plus] : info;
        }
        var v = Asm.GetName().Version;
        return v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }

    private static DateTime ReadBuildDate()
    {
        try
        {
            var path = Environment.ProcessPath;
            return string.IsNullOrEmpty(path) ? DateTime.Now : File.GetLastWriteTime(path);
        }
        catch
        {
            return DateTime.Now;
        }
    }
}
