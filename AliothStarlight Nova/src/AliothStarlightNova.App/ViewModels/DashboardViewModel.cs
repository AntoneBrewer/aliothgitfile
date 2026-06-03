using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using AliothStarlightNova.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using System.Collections.ObjectModel;

namespace AliothStarlightNova.App.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly DeviceManager _deviceManager;
    private readonly ISceneManager _sceneManager;
    private readonly DispatcherQueue _dispatcher;

    [ObservableProperty] private int _totalDevices;
    [ObservableProperty] private int _connectedDevices;
    [ObservableProperty] private int _activeScenes;
    [ObservableProperty] private int _masterBrightness = 100;
    [ObservableProperty] private bool _isDiscovering;

    public ObservableCollection<DeviceCardModel> AllDevices { get; } = [];
    public ObservableCollection<Scene> RecentScenes { get; } = [];

    public DashboardViewModel(DeviceManager deviceManager, ISceneManager sceneManager)
    {
        _deviceManager = deviceManager;
        _sceneManager = sceneManager;
        _dispatcher = DispatcherQueue.GetForCurrentThread();

        _deviceManager.DeviceAdded += OnDeviceChanged;
        _deviceManager.DeviceRemoved += OnDeviceChanged;
        _sceneManager.ScenesChanged += OnScenesChanged;

        Refresh();
    }

    public void Refresh()
    {
        AllDevices.Clear();
        foreach (var (_, device) in _deviceManager.Devices)
        {
            AllDevices.Add(new DeviceCardModel(device));
        }

        TotalDevices = AllDevices.Count;
        ConnectedDevices = AllDevices.Count(d => d.Status == ConnectionStatus.Connected);

        RecentScenes.Clear();
        foreach (var scene in _sceneManager.Scenes.Take(6))
            RecentScenes.Add(scene);
        ActiveScenes = _sceneManager.Scenes.Count;
    }

    [RelayCommand]
    private async Task AllOffAsync()
        => await _deviceManager.SetAllPowerAsync(false);

    [RelayCommand]
    private async Task ApplyLastSceneAsync()
    {
        var last = _sceneManager.Scenes.LastOrDefault();
        if (last is not null)
            await _sceneManager.ApplySceneAsync(last);
    }

    partial void OnMasterBrightnessChanged(int value)
        => _ = SetMasterBrightnessAsync(value);

    private async Task SetMasterBrightnessAsync(int value)
    {
        foreach (var device in _deviceManager.Devices.Values
            .Where(d => d.Info.Status == ConnectionStatus.Connected && d.Capabilities.SupportsBrightness))
        {
            try { await device.SetBrightnessAsync(value); } catch { }
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsDiscovering = true;
        await _deviceManager.DiscoverAllDevicesAsync();
        _dispatcher.TryEnqueue(Refresh);
        IsDiscovering = false;
    }

    private void OnDeviceChanged(object? sender, IRgbDevice _)
        => _dispatcher.TryEnqueue(Refresh);

    private void OnScenesChanged(object? sender, EventArgs _)
        => _dispatcher.TryEnqueue(Refresh);
}

public sealed class DeviceCardModel(IRgbDevice device)
{
    public IRgbDevice Device { get; } = device;
    public string DeviceId => Device.Info.Id;
    public string DeviceName => Device.Info.Name;
    public string BrandId => Device.Info.BrandId;
    public ConnectionStatus Status => Device.Info.Status;
    public string StatusText => Device.Info.Status.ToString();
    public string BrandDisplayName => Device.Info.BrandId;
    public string DeviceTypeText => Device.Info.Type.ToString();
}
