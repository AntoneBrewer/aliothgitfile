using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using AliothStarlightNova.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using System.Collections.ObjectModel;

namespace AliothStarlightNova.App.ViewModels;

public sealed partial class SyncTabViewModel : ObservableObject
{
    private readonly ISyncService _syncService;
    private readonly DeviceManager _deviceManager;
    private readonly ILogger<SyncTabViewModel> _logger;
    private readonly DispatcherQueue _dispatcher;

    [ObservableProperty] private bool _isSyncing;
    [ObservableProperty] private string _statusMessage = "";
    public ObservableCollection<SyncGroup> SyncGroups { get; } = [];
    public ObservableCollection<IRgbDevice> AvailableDevices { get; } = [];

    public SyncTabViewModel(ISyncService syncService, DeviceManager deviceManager, ILogger<SyncTabViewModel> logger)
    {
        _syncService = syncService;
        _deviceManager = deviceManager;
        _logger = logger;
        _dispatcher = DispatcherQueue.GetForCurrentThread();

        _syncService.SyncGroupChanged += OnSyncGroupChanged;
        _deviceManager.DeviceAdded += OnDeviceChanged;
        _deviceManager.DeviceRemoved += OnDeviceChanged;

        LoadSyncGroups();
        LoadDevices();
    }

    private void LoadSyncGroups()
    {
        _dispatcher.TryEnqueue(() =>
        {
            SyncGroups.Clear();
            foreach (var group in _syncService.SyncGroups)
            {
                SyncGroups.Add(group);
            }
            IsSyncing = _syncService.IsSyncing;
        });
    }

    private void LoadDevices()
    {
        _dispatcher.TryEnqueue(() =>
        {
            AvailableDevices.Clear();
            foreach (var device in _deviceManager.Devices.Values)
            {
                AvailableDevices.Add(device);
            }
        });
    }

    [RelayCommand]
    public void CreateSyncGroup()
    {
        try
        {
            if (AvailableDevices.Count < 2)
            {
                StatusMessage = "Need at least 2 devices to create a sync group";
                return;
            }

            var deviceIds = AvailableDevices.Select(d => d.Info.Id).ToList();
            var groupName = $"Sync Group {DateTime.Now:HH:mm:ss}";
            _syncService.CreateSyncGroup(groupName, deviceIds);
            
            StatusMessage = $"Created: {groupName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _logger.LogError(ex, "Failed to create sync group");
        }
    }

    [RelayCommand]
    public void RemoveSyncGroup(SyncGroup group)
    {
        try
        {
            _syncService.RemoveSyncGroup(group.Id);
            StatusMessage = $"Removed: {group.Name}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _logger.LogError(ex, "Failed to remove sync group");
        }
    }

    [RelayCommand]
    public async Task StartSync()
    {
        try
        {
            if (SyncGroups.Count == 0)
            {
                StatusMessage = "Create a sync group first";
                return;
            }

            await _syncService.StartSyncAsync();
            IsSyncing = _syncService.IsSyncing;
            StatusMessage = "Sync started";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _logger.LogError(ex, "Failed to start sync");
        }
    }

    [RelayCommand]
    public void StopSync()
    {
        try
        {
            _syncService.StopSync();
            IsSyncing = _syncService.IsSyncing;
            StatusMessage = "Sync stopped";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _logger.LogError(ex, "Failed to stop sync");
        }
    }

    private void OnSyncGroupChanged(object? sender, SyncGroup group)
    {
        LoadSyncGroups();
    }

    private void OnDeviceChanged(object? sender, IRgbDevice device)
    {
        LoadDevices();
    }
}
