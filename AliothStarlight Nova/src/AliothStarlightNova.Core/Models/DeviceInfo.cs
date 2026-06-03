using AliothStarlightNova.Core.Enums;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AliothStarlightNova.Core.Models;

/// <summary>Mutable device metadata. Implements INPC so UI can bind to Status changes in-place.</summary>
public sealed class DeviceInfo : INotifyPropertyChanged
{
    private ConnectionStatus _status = ConnectionStatus.Disconnected;

    public string Id { get; }
    public string Name { get; }
    public DeviceType Type { get; }
    public string BrandId { get; }
    public string? ModelNumber { get; init; }
    public string? FirmwareVersion { get; init; }
    public string? IconPath { get; init; }

    public ConnectionStatus Status
    {
        get => _status;
        set { if (_status != value) { _status = value; OnPropertyChanged(); } }
    }

    public DeviceInfo(string id, string name, DeviceType type, string brandId)
    {
        Id = id;
        Name = name;
        Type = type;
        BrandId = brandId;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
