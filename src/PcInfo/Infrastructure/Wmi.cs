using System.Management;

namespace PcInfo.Infrastructure;

/// <summary>Små, feltåliga hjälpmetoder för WMI. Fel ger tomma resultat i stället för undantag.</summary>
public static class Wmi
{
    public const string Cimv2 = @"root\cimv2";
    public const string Storage = @"root\Microsoft\Windows\Storage";
    public const string Defender = @"root\Microsoft\Windows\Defender";
    public const string SecurityCenter = @"root\SecurityCenter2";
    public const string RootWmi = @"root\wmi";

    public static List<ManagementBaseObject> Query(string query, string scope = Cimv2, int timeoutSeconds = 15)
    {
        try
        {
            var options = new System.Management.EnumerationOptions { Timeout = TimeSpan.FromSeconds(timeoutSeconds), ReturnImmediately = true };
            using var searcher = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query), options);
            return searcher.Get().Cast<ManagementBaseObject>().ToList();
        }
        catch
        {
            return [];
        }
    }

    public static ManagementBaseObject? First(string query, string scope = Cimv2) => Query(query, scope).FirstOrDefault();

    public static object? Raw(ManagementBaseObject? o, string prop)
    {
        if (o is null) return null;
        try { return o[prop]; }
        catch { return null; }
    }

    public static string Str(ManagementBaseObject? o, string prop) => Raw(o, prop)?.ToString()?.Trim() ?? "";

    public static long Long(ManagementBaseObject? o, string prop)
    {
        try { return Raw(o, prop) is { } v ? Convert.ToInt64(v) : 0; }
        catch { return 0; }
    }

    public static int Int(ManagementBaseObject? o, string prop)
    {
        try { return Raw(o, prop) is { } v ? (int)Math.Min(int.MaxValue, Convert.ToInt64(v)) : 0; }
        catch { return 0; }
    }

    public static int? IntOrNull(ManagementBaseObject? o, string prop)
    {
        try { return Raw(o, prop) is { } v ? (int)Math.Min(int.MaxValue, Convert.ToInt64(v)) : null; }
        catch { return null; }
    }

    public static bool? Bool(ManagementBaseObject? o, string prop)
    {
        try { return Raw(o, prop) is { } v ? Convert.ToBoolean(v) : null; }
        catch { return null; }
    }

    public static DateTime? Date(ManagementBaseObject? o, string prop)
    {
        var s = Str(o, prop);
        if (s.Length < 14) return null;
        try { return ManagementDateTimeConverter.ToDateTime(s); }
        catch { return null; }
    }
}
