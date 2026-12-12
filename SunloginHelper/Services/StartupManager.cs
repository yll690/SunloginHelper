using System.Reflection;
using Microsoft.Win32;

namespace SunloginHelper.Services;

internal static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "SunloginHelper";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            var value = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(value) &&
                   value.Contains("SunloginHelper.exe", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, true);
            if (key is null)
                return;

            if (!enabled)
            {
                key.DeleteValue(ValueName, false);
                return;
            }

            var exe = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exe))
                return;
            key.SetValue(ValueName, $"\"{exe}\"", RegistryValueKind.String);
        }
        catch (Exception)
        {
            // 注册表不可写时不抛异常，设置窗口会再次读取实际状态。
        }
    }
}
