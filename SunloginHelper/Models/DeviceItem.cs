using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace SunloginHelper.Models;

public sealed class DeviceItem : INotifyPropertyChanged
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _name = string.Empty;
    private string _deviceId = string.Empty;
    private string _verificationCode = string.Empty;
    private DateTime? _lastConnectedAt;
    private string _note = string.Empty;
    private string _source = "手动";
    private bool _isHidden;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id
    {
        get => _id;
        set => SetField(ref _id, value);
    }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string DeviceId
    {
        get => _deviceId;
        set => SetField(ref _deviceId, value);
    }

    public string VerificationCode
    {
        get => _verificationCode;
        set => SetField(ref _verificationCode, value);
    }

    public DateTime? LastConnectedAt
    {
        get => _lastConnectedAt;
        set
        {
            if (SetField(ref _lastConnectedAt, value))
            {
                OnPropertyChanged(nameof(LastConnectedText));
                OnPropertyChanged(nameof(LastConnectedSortKey));
            }
        }
    }

    public string Note
    {
        get => _note;
        set => SetField(ref _note, value);
    }

    public string Source
    {
        get => _source;
        set => SetField(ref _source, value);
    }

    public bool IsHidden
    {
        get => _isHidden;
        set => SetField(ref _isHidden, value);
    }

    public string LastConnectedText => LastConnectedAt?.ToString("yyyy-MM-dd HH:mm") ?? "—";

    [JsonIgnore]
    public DateTime LastConnectedSortKey => LastConnectedAt ?? DateTime.MinValue;

    public DeviceItem Clone() => new()
    {
        Id = Id,
        Name = Name,
        DeviceId = DeviceId,
        VerificationCode = VerificationCode,
        LastConnectedAt = LastConnectedAt,
        Note = Note,
        Source = Source,
        IsHidden = IsHidden
    };

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName ?? string.Empty));
}
