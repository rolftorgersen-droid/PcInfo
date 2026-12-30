using System.Text.Json;

namespace PcInfo.Services;

/// <summary>Programinställningar, sparas i %LocalAppData%\PcInfo\settings.json.</summary>
public sealed class AppSettings
{
    private static readonly string FilePath = Path.Combine(AppInfo.DataFolder, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static AppSettings Current { get; } = Load();

    /// <summary>Mappen där en rapport sparades senast (tom = Dokument).</summary>
    public string ReportFolder { get; set; } = "";

    /// <summary>Leta efter nya versioner vid start och var tolfte timme.</summary>
    public bool CheckForUpdates { get; set; } = true;
    /// <summary>Egen adress till versionsfilen (tom = rolfit.se).</summary>
    public string UpdateUrl { get; set; } = "";
    /// <summary>Version som användaren valt att hoppa över.</summary>
    public string SkippedVersion { get; set; } = "";

    /// <summary>Utseende: "soft" = stilen Mjuk (ljus, standard), "dark" = mörkt.</summary>
    public string Theme { get; set; } = "soft";

    /// <summary>Språk: "sv", "en" eller tomt = samma som Windows (se L.cs).</summary>
    public string Language { get; set; } = "";

    private static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch { /* trasig fil – använd standardvärden */ }
        return new AppSettings();
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json)); }
        catch { /* inte kritiskt */ }
    }
}
