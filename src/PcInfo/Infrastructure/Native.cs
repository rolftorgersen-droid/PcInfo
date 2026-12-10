using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace PcInfo.Infrastructure;

/// <summary>Win32-anrop och registerläsning som inte kräver administratörsrättigheter.</summary>
public static class Native
{
    public static bool IsAdmin()
    {
        try
        {
            using var id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    // ----- Firmware (UEFI eller äldre BIOS) -----

    [DllImport("kernel32.dll")]
    private static extern bool GetFirmwareType(out int firmwareType);

    public static string FirmwareType()
    {
        try
        {
            if (GetFirmwareType(out var t))
                return t switch { 1 => "BIOS (Legacy)", 2 => "UEFI", _ => "" };
        }
        catch
        {
            // Äldre Windows
        }
        return "";
    }

    // ----- TPM via TBS (fungerar utan admin) -----

    [StructLayout(LayoutKind.Sequential)]
    private struct TpmDeviceInfo
    {
        public uint StructVersion;
        public uint TpmVersion;
        public uint TpmInterfaceType;
        public uint TpmImpRevision;
    }

    [DllImport("tbs.dll")]
    private static extern uint Tbsi_GetDeviceInfo(uint size, ref TpmDeviceInfo info);

    /// <summary>Returnerar (finns, version) – version är "1.2" eller "2.0".</summary>
    public static (bool? present, string version) Tpm()
    {
        try
        {
            var info = new TpmDeviceInfo { StructVersion = 1 };
            var rc = Tbsi_GetDeviceInfo((uint)Marshal.SizeOf<TpmDeviceInfo>(), ref info);
            if (rc == 0)
                return (true, info.TpmVersion switch { 1 => "1.2", 2 => "2.0", _ => "" });
            // 0x8028400F = TBS_E_TPM_NOT_FOUND
            if (rc == 0x8028400F) return (false, "");
        }
        catch
        {
            // tbs.dll saknas
        }
        return (null, "");
    }

    // ----- Processorbelastning -----

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out long idleTime, out long kernelTime, out long userTime);

    /// <summary>
    /// Mäter processorbelastningen för hela datorn under en kort stund, utan den tid PcInfo själv använder.
    /// WMI:s LoadPercentage är en ögonblicksbild som ofta visar en tillfällig topp.
    /// </summary>
    public static int? MeasureCpuLoad(int milliseconds = 1000)
    {
        try
        {
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            if (!GetSystemTimes(out var idle1, out var kernel1, out var user1)) return null;
            var own1 = self.TotalProcessorTime.Ticks;
            Thread.Sleep(milliseconds);
            if (!GetSystemTimes(out var idle2, out var kernel2, out var user2)) return null;
            self.Refresh();
            var own2 = self.TotalProcessorTime.Ticks;

            // Kärntiden innehåller vilotiden. Alla värden är i 100 ns-enheter, summerat över alla kärnor.
            double total = (kernel2 - kernel1) + (user2 - user1);
            if (total <= 0) return null;
            double busy = total - (idle2 - idle1) - (own2 - own1);
            return (int)Math.Round(Math.Clamp(busy / total, 0, 1) * 100);
        }
        catch
        {
            return null;
        }
    }

    // ----- Register -----

    public static object? Reg(RegistryHive hive, string path, string name, RegistryView view = RegistryView.Registry64)
    {
        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, view);
            using var key = root.OpenSubKey(path);
            return key?.GetValue(name);
        }
        catch
        {
            return null;
        }
    }

    public static string RegStr(RegistryHive hive, string path, string name) =>
        Reg(hive, path, name)?.ToString()?.Trim() ?? "";

    public static int? RegInt(RegistryHive hive, string path, string name)
    {
        try { return Reg(hive, path, name) is { } v ? Convert.ToInt32(v) : null; }
        catch { return null; }
    }

    public static bool KeyExists(RegistryHive hive, string path)
    {
        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = root.OpenSubKey(path);
            return key is not null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Kör kod på en egen STA-tråd (krävs för vissa COM-objekt, t.ex. Shell.Application).</summary>
    public static T? RunSta<T>(Func<T> func, int timeoutMs = 8000)
    {
        T? result = default;
        var thread = new Thread(() =>
        {
            try { result = func(); }
            catch { /* ignoreras */ }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return thread.Join(timeoutMs) ? result : default;
    }
}
