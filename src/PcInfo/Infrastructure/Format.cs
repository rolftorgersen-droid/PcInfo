using System.Globalization;

namespace PcInfo.Infrastructure;

public static class Format
{
    public static readonly CultureInfo Sv = CultureInfo.GetCultureInfo("sv-SE");

    /// <summary>Storlek i binära enheter (1 GB = 1024³ byte), som Utforskaren visar.</summary>
    public static string Bytes(long bytes)
    {
        if (bytes <= 0) return "–";
        string[] u = ["B", "kB", "MB", "GB", "TB", "PB"];
        double v = bytes;
        int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        var fmt = i == 0 ? "0" : v >= 100 ? "0" : "0.#";
        return $"{v.ToString(fmt, Sv)} {u[i]}";
    }

    /// <summary>Diskstorlek som tillverkare anger den (1 GB = 1000³ byte), t.ex. "1 TB" eller "512 GB".</summary>
    public static string DiskSize(long bytes)
    {
        if (bytes <= 0) return "–";
        double gb = bytes / 1e9;
        return gb >= 1000 ? $"{(gb / 1000).ToString("0.#", Sv)} TB" : $"{gb.ToString("0", Sv)} GB";
    }

    public static string Mhz(int mhz) =>
        mhz <= 0 ? "–" : mhz >= 1000 ? $"{(mhz / 1000.0).ToString("0.00", Sv)} GHz" : $"{mhz} MHz";

    public static string Percent(double p) => p.ToString("0", Sv) + " %";

    public static string Date(DateTime? d) => d is null ? "" : d.Value.ToString("yyyy-MM-dd", Sv);

    public static string DateAndTime(DateTime? d) => d is null ? "" : d.Value.ToString("yyyy-MM-dd HH:mm", Sv);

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
        if (days < 1) return "idag";
        if (days < 60) return $"{(int)days} dagar sedan";
        if (days < 730) return $"{(int)(days / 30.4)} månader sedan";
        return $"{(days / 365.25).ToString("0.#", Sv)} år sedan";
    }

    public static string YesNo(bool? b, string yes = "Ja", string no = "Nej", string unknown = "Okänt") =>
        b is null ? unknown : b.Value ? yes : no;

    public static string LinkSpeed(long bitsPerSecond)
    {
        if (bitsPerSecond <= 0) return "–";
        if (bitsPerSecond >= 1_000_000_000) return $"{(bitsPerSecond / 1_000_000_000d).ToString("0.#", Sv)} Gbit/s";
        if (bitsPerSecond >= 1_000_000) return $"{(bitsPerSecond / 1_000_000d).ToString("0.#", Sv)} Mbit/s";
        return $"{(bitsPerSecond / 1000d).ToString("0.#", Sv)} kbit/s";
    }

    public static string Mac(string raw)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length < 12) return "";
        return string.Join("-", Enumerable.Range(0, raw.Length / 2).Select(i => raw.Substring(i * 2, 2)));
    }

    public static string SeverityText(Models.Severity s) => s switch
    {
        Models.Severity.Good => "Bra",
        Models.Severity.Info => "Tips",
        Models.Severity.Warning => "Varning",
        Models.Severity.Critical => "Allvarligt",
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
