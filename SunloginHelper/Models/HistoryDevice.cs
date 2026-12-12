namespace SunloginHelper.Models;

public sealed class HistoryDevice
{
    public string FastCode { get; set; } = string.Empty;
    public string CheckCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? LastConnectedAt { get; set; }
}
