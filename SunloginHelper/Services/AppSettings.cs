using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SunloginHelper.Services;

public sealed class AppSettings
{
    public int IdX { get; set; } = 310;
    public int IdY { get; set; } = 340;
    public int CodeX { get; set; } = 500;
    public int CodeY { get; set; } = 340;
    public int ConnectX { get; set; } = 672;
    public int ConnectY { get; set; } = 340;
    public int NavX { get; set; } = 88;
    public int NavY { get; set; } = 125;
    public bool ClickRemoteAssistTab { get; set; } = true;
    public bool AutoConnect { get; set; } = true;
    public bool SnapEnabled { get; set; } = true;
    public bool ImportOnStartup { get; set; } = true;
    public bool FillMissingFromHistory { get; set; } = true;
    public int WindowGap { get; set; } = 0;
    public int HelperWidth { get; set; } = 420;

    public AppSettings Clone()
    {
        var json = JsonSerializer.Serialize(this, JsonOptions);
        return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
    }

    public void ApplyFrom(AppSettings other)
    {
        IdX = other.IdX;
        IdY = other.IdY;
        CodeX = other.CodeX;
        CodeY = other.CodeY;
        ConnectX = other.ConnectX;
        ConnectY = other.ConnectY;
        NavX = other.NavX;
        NavY = other.NavY;
        ClickRemoteAssistTab = other.ClickRemoteAssistTab;
        AutoConnect = other.AutoConnect;
        SnapEnabled = other.SnapEnabled;
        ImportOnStartup = other.ImportOnStartup;
        FillMissingFromHistory = other.FillMissingFromHistory;
        WindowGap = other.WindowGap;
        HelperWidth = other.HelperWidth;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };
}

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(AppPaths.SettingsFile))
                return new AppSettings();
            var json = File.ReadAllText(AppPaths.SettingsFile);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch (Exception)
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            File.WriteAllText(AppPaths.SettingsFile,
                JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception)
        {
            // 配置写入失败不影响主流程。
        }
    }
}
