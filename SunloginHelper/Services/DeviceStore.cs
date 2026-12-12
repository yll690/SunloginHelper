using System.IO;
using System.Text.Json;
using System.Text.Encodings.Web;
using SunloginHelper.Models;

namespace SunloginHelper.Services;

internal static class DeviceStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static List<DeviceItem> Load()
    {
        try
        {
            if (!File.Exists(AppPaths.DevicesFile))
                return new List<DeviceItem>();
            var json = File.ReadAllText(AppPaths.DevicesFile);
            return JsonSerializer.Deserialize<List<DeviceItem>>(json, JsonOptions) ?? new List<DeviceItem>();
        }
        catch (Exception)
        {
            return new List<DeviceItem>();
        }
    }

    public static void Save(IEnumerable<DeviceItem> devices)
    {
        try
        {
            File.WriteAllText(AppPaths.DevicesFile,
                JsonSerializer.Serialize(devices.ToList(), JsonOptions));
        }
        catch (Exception)
        {
            // 设备写入失败时仅在状态栏提示，不中断连接操作。
        }
    }

    public static int MergeHistory(IList<DeviceItem> devices, IReadOnlyList<HistoryDevice> history, bool fillMissing)
    {
        var changed = 0;
        foreach (var item in history)
        {
            if (string.IsNullOrWhiteSpace(item.FastCode))
                continue;

            var existing = devices.FirstOrDefault(d => d.DeviceId == item.FastCode);
            if (existing is null)
            {
                devices.Add(new DeviceItem
                {
                    Name = string.Empty,
                    DeviceId = item.FastCode,
                    VerificationCode = item.CheckCode,
                    LastConnectedAt = item.LastConnectedAt,
                    Note = item.Description,
                    Source = "向日葵历史"
                });
                changed++;
                continue;
            }

            var newer = item.LastConnectedAt.HasValue &&
                        (!existing.LastConnectedAt.HasValue || item.LastConnectedAt > existing.LastConnectedAt);

            if (existing.IsHidden)
            {
                // 隐藏后不因重复同步而恢复；只有出现新的远控时间才重新显示。
                if (!newer)
                    continue;
                existing.IsHidden = false;
                changed++;
            }

            if (!string.IsNullOrWhiteSpace(item.Description) && string.IsNullOrWhiteSpace(existing.Note))
                existing.Note = item.Description;

            if (fillMissing && !string.IsNullOrWhiteSpace(item.CheckCode) &&
                string.IsNullOrWhiteSpace(existing.VerificationCode))
            {
                existing.VerificationCode = item.CheckCode;
                changed++;
            }

            if (newer)
            {
                existing.LastConnectedAt = item.LastConnectedAt;
                changed++;
            }

            if (existing.Source == "手动")
                existing.Source = "手动+历史";
        }

        return changed;
    }
}
