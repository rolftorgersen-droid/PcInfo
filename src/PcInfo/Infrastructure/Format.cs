using System.Globalization;

namespace PcInfo.Infrastructure;

public static class Format
{
    private static CultureInfo Culture => L.Culture;

    /// <summary>Storlek i binära enheter (1 GB = 1024³ byte), som Utforskaren visar.</summary>
    public static string Bytes(long bytes)
    {
        if (bytes <= 0) return "–";
        string[] u = ["B", "kB", "MB", "GB", "TB", "PB"];
        double v = bytes;
        int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        var fmt = i == 0 ? "0" : v >= 100 ? "0" : "0.#";
        return $"{v.ToString(fmt, Culture)} {u[i]}";
    }

    /// <summary>Diskstorlek som tillverkare anger den (1 GB = 1000³ byte), t.ex. "1 TB" eller "512 GB".</summary>
    public static string DiskSize(long bytes)
    {
        if (bytes <= 0) return "–";
        double gb = bytes / 1e9;
        return gb >= 1000 ? $"{(gb / 1000).ToString("0.#", Culture)} TB" : $"{gb.ToString("0", Culture)} GB";
    }

    public static string Mhz(int mhz) =>
        mhz <= 0 ? "–" : mhz >= 1000 ? $"{(mhz / 1000.0).ToString("0.00", Culture)} GHz" : $"{mhz} MHz";

    public static string Percent(double p) => p.ToString("0", Culture) + L.T(" %", "%");

    public static string Date(DateTime? d) => d is null ? "" : d.Value.ToString("yyyy-MM-dd", Culture);

    public static string DateAndTime(DateTime? d) => d is null ? "" : d.Value.ToString("yyyy-MM-dd HH:mm", Culture);

    public static string Duration(TimeSpan? t)
    {
        if (t is null) return "";
        var v = t.Value;
        if (v.TotalDays >= 1) return $"{(int)v.TotalDays} d {v.Hours} h";
        if (v.TotalHours >= 1) return $"{v.Hours} h {v.Minutes} min";
        return $"{v.Minutes} min";
    }

    public static string Age(DateTime? d)
    {
        if (d is null) return "";
        var days = (DateTime.Now - d.Value).TotalDays;
        if (days < 1) return L.T("idag", "today");
        if (days < 60) return L.T($"{(int)days} dagar sedan", $"{(int)days} days ago");
        if (days < 730) return L.T($"{(int)(days / 30.4)} månader sedan", $"{(int)(days / 30.4)} months ago");
        return L.T($"{(days / 365.25).ToString("0.#", Culture)} år sedan", $"{(days / 365.25).ToString("0.#", Culture)} years ago");
    }

    public static string YesNo(bool? b, string? yes = null, string? no = null, string? unknown = null) =>
        b is null ? unknown ?? L.T("Okänt", "Unknown") : b.Value ? yes ?? L.T("Ja", "Yes") : no ?? L.T("Nej", "No");

    public static string LinkSpeed(long bitsPerSecond)
    {
        if (bitsPerSecond <= 0) return "–";
        if (bitsPerSecond >= 1_000_000_000) return $"{(bitsPerSecond / 1_000_000_000d).ToString("0.#", Culture)} Gbit/s";
        if (bitsPerSecond >= 1_000_000) return $"{(bitsPerSecond / 1_000_000d).ToString("0.#", Culture)} Mbit/s";
        return $"{(bitsPerSecond / 1000d).ToString("0.#", Culture)} kbit/s";
    }

    public static string Mac(string raw)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length < 12) return "";
        return string.Join("-", Enumerable.Range(0, raw.Length / 2).Select(i => raw.Substring(i * 2, 2)));
    }

    public static string SeverityText(Models.Severity s) => s switch
    {
        Models.Severity.Good => L.T("Bra", "Good"),
        Models.Severity.Info => L.T("Tips", "Tip"),
        Models.Severity.Warning => L.T("Varning", "Warning"),
        Models.Severity.Critical => L.T("Allvarligt", "Critical"),
        _ => "",
    };

    /// <summary>Färg (hex) per allvarlighetsgrad – samma i programmet och i rapporterna.</summary>
    public static string SeverityHex(Models.Severity s) => s switch
    {
        Models.Severity.Good => "#10B981",
        Models.Severity.Info => "#3B82F6",
        Models.Severity.Warning => "#F59E0B",
        Models.Severity.Critical => "#EF4444",
        _ => "#6B7280",
    };

    /// <summary>Färg för totalpoängen.</summary>
    public static string ScoreHex(int score) =>
        score >= 75 ? "#10B981" : score >= 50 ? "#F59E0B" : "#EF4444";
}
