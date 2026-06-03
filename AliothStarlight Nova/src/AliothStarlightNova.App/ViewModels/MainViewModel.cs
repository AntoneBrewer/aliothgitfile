using AliothStarlightNova.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AliothStarlightNova.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly DeviceManager _deviceManager;

    [ObservableProperty] private int _connectedDeviceCount;
    [ObservableProperty] private bool _isDiscovering;
    [ObservableProperty] private string _statusMessage = "Ready";

    public MainViewModel(DeviceManager deviceManager)
    {
        _deviceManager = deviceManager;
        _deviceManager.DeviceAdded += (_, _) => UpdateCounts();
        _deviceManager.DeviceRemoved += (_, _) => UpdateCounts();
    }

    private void UpdateCounts()
    {
        ConnectedDeviceCount = _deviceManager.Devices.Count;
    }

    [RelayCommand]
    private async Task DiscoverAsync()
    {
        IsDiscovering = true;
        StatusMessage = "Discovering devices...";
        await _deviceManager.DiscoverAllDevicesAsync();
        StatusMessage = $"Found {_deviceManager.Devices.Count} devices";
        IsDiscovering = false;
    }
}
