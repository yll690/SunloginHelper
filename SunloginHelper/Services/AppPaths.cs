using System.IO;

namespace SunloginHelper.Services;

internal static class AppPaths
{
    public static string DataDir { get; } = Initialize();

    public static string DevicesFile => Path.Combine(DataDir, "devices.json");

    public static string SettingsFile => Path.Combine(DataDir, "settings.json");

    public static string ErrorLog => Path.Combine(DataDir, "error.log");

    private static string Initialize()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SunloginHelper");
        Directory.CreateDirectory(dir);
        return dir;
    }
}
