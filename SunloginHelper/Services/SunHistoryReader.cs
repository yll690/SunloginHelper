using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SunloginHelper.Models;

namespace SunloginHelper.Services;

internal sealed class SunHistoryReader
{
    private static readonly Regex FastCodeRegex = new(@"fastcode:\s*(\d{6,12})", RegexOptions.Compiled);
    private static readonly Regex TimeRegex = new(@"(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})", RegexOptions.Compiled);
    private static readonly Regex FastCodePasswordRegex = new(@"^\s*(\d{6,12})\s*=\s*(.*?)\s*$", RegexOptions.Compiled);

    public IReadOnlyList<HistoryDevice> Read()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var root = Path.Combine(appData, "Oray", "AweSun");
        var configPath = Path.Combine(root, "accounts", "fsCodeData", "config");

        var map = new Dictionary<string, HistoryDevice>(StringComparer.Ordinal);

        try
        {
            if (!File.Exists(configPath))
                throw new FileNotFoundException();
            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in doc.RootElement.EnumerateArray())
                {
                    var code = ReadString(element, "fastCode");
                    if (string.IsNullOrWhiteSpace(code))
                        continue;

                    map[code] = new HistoryDevice
                    {
                        FastCode = code,
                        CheckCode = ReadString(element, "checkCode"),
                        Description = ReadString(element, "description")
                    };
                }
            }
        }
        catch (Exception)
        {
            // 快速连接配置不可读时仍从日志中恢复历史。
        }

        ApplyTimesFromLogs(root, map);
        ApplyTimesFromHostFiles(root, map);
        ApplyPasswordsFromLegacyConfig(appData, map);

        return map.Values
            .OrderByDescending(x => x.LastConnectedAt ?? DateTime.MinValue)
            .ToList();
    }

    private static string ReadString(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(name, out var value) ||
            value.ValueKind == JsonValueKind.Null)
            return string.Empty;
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.ToString();
    }

    private static void ApplyTimesFromLogs(string root, Dictionary<string, HistoryDevice> map)
    {
        var logDir = Path.Combine(root, "log");
        if (!Directory.Exists(logDir) || map.Count == 0)
            return;

        foreach (var file in Directory.EnumerateFiles(logDir, "shell*.log"))
        {
            try
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                while (reader.ReadLine() is { } line)
                {
                    var codeMatch = FastCodeRegex.Match(line);
                    if (!codeMatch.Success)
                        continue;
                    var timeMatch = TimeRegex.Match(line);
                    if (!timeMatch.Success)
                        continue;

                    if (DateTime.TryParseExact(timeMatch.Groups[1].Value,
                            "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var time))
                    {
                        var code = codeMatch.Groups[1].Value;
                        if (!map.ContainsKey(code))
                            map[code] = new HistoryDevice { FastCode = code };
                        UpdateLast(map, code, time);
                    }
                }
            }
            catch (IOException)
            {
                // 日志正在被向日葵写入时跳过该文件。
            }
            catch (UnauthorizedAccessException)
            {
                // 无权限读取时跳过。
            }
        }
    }

    private static void ApplyTimesFromHostFiles(string root, Dictionary<string, HistoryDevice> map)
    {
        var accountsDir = Path.Combine(root, "accounts");
        if (!Directory.Exists(accountsDir) || map.Count == 0)
            return;

        string[] accountDirs;
        try
        {
            accountDirs = Directory.GetDirectories(accountsDir);
        }
        catch (Exception)
        {
            return;
        }

        foreach (var account in accountDirs)
        {
            foreach (var code in map.Keys.ToList())
            {
                foreach (var prefix in new[] { "k", string.Empty })
                {
                    var path = Path.Combine(account, "hosts", prefix + code, "remote");
                    try
                    {
                        if (File.Exists(path))
                            UpdateLast(map, code, File.GetLastWriteTime(path));
                    }
                    catch (Exception)
                    {
                        // 忽略单个设备文件错误。
                    }
                }
            }
        }
    }

    private static void ApplyPasswordsFromLegacyConfig(string appData, Dictionary<string, HistoryDevice> map)
    {
        var path = Path.Combine(appData, "Oray", "AweSunRemote", "config.ini");
        if (!File.Exists(path) || map.Count == 0)
            return;

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            while (reader.ReadLine() is { } line)
            {
                if (line.TrimStart().StartsWith('['))
                    continue;
                var match = FastCodePasswordRegex.Match(line);
                if (!match.Success)
                    continue;
                var code = match.Groups[1].Value;
                var password = match.Groups[2].Value.Trim();
                if (password.Length == 0)
                    continue;
                if (map.TryGetValue(code, out var device) && string.IsNullOrWhiteSpace(device.CheckCode))
                    device.CheckCode = password;
            }
        }
        catch (Exception)
        {
            // 旧版配置不可读时忽略。
        }
    }

    private static void UpdateLast(Dictionary<string, HistoryDevice> map, string code, DateTime time)
    {
        if (!map.TryGetValue(code, out var device))
            return;
        if (!device.LastConnectedAt.HasValue || time > device.LastConnectedAt.Value)
            device.LastConnectedAt = time;
    }
}
