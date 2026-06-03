using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using Microsoft.Extensions.Logging;

namespace AliothStarlightNova.Core.Services;

public sealed class SyncService : ISyncService, IDisposable
{
    private readonly DeviceManager _deviceManager;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<SyncService> _logger;
    private readonly List<SyncGroup> _groups = [];
    private CancellationTokenSource? _cts;
    private Task? _syncTask;

    public IReadOnlyList<SyncGroup> SyncGroups => _groups.AsReadOnly();
    public bool IsSyncing => _syncTask is { IsCompleted: false };
    public event EventHandler<SyncGroup>? SyncGroupChanged;

    public SyncService(DeviceManager deviceManager, ISettingsService settingsService, ILogger<SyncService> logger)
    {
        _deviceManager = deviceManager;
        _settingsService = settingsService;
        _logger = logger;

        // Load persisted sync groups
        foreach (var group in _settingsService.Settings.SyncGroups)
        {
            _groups.Add(group);
        }
    }

    public SyncGroup CreateSyncGroup(string name, IEnumerable<string> deviceIds, string? leaderDeviceId = null)
    {
        var ids = deviceIds.ToList();
        var group = new SyncGroup
        {
            Name = name,
            DeviceIds = ids,
            LeaderDeviceId = leaderDeviceId ?? ids.FirstOrDefault(),
            IsActive = true
        };
        _groups.Add(group);
        _settingsService.Settings.SyncGroups.Add(group);
        _ = _settingsService.SaveAsync();
        SyncGroupChanged?.Invoke(this, group);
        return group;
    }

    public void UpdateSyncGroup(SyncGroup group)
    {
        var idx = _groups.FindIndex(g => g.Id == group.Id);
        if (idx >= 0)
        {
            _groups[idx] = group;
            var settingsIdx = _settingsService.Settings.SyncGroups.FindIndex(g => g.Id == group.Id);
            if (settingsIdx >= 0)
            {
                _settingsService.Settings.SyncGroups[settingsIdx] = group;
                _ = _settingsService.SaveAsync();
            }
        }
        SyncGroupChanged?.Invoke(this, group);
    }

    public void RemoveSyncGroup(string groupId)
    {
        _groups.RemoveAll(g => g.Id == groupId);
        _settingsService.Settings.SyncGroups.RemoveAll(g => g.Id == groupId);
        _ = _settingsService.SaveAsync();
    }

    public Task StartSyncAsync(CancellationToken ct = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _syncTask = RunSyncLoopAsync(_cts.Token);
        return Task.CompletedTask;
    }

    private async Task RunSyncLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                foreach (var group in _groups.Where(g => g.IsActive))
                    await SyncGroupAsync(group, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sync loop error");
        }
    }

    private async Task SyncGroupAsync(SyncGroup group, CancellationToken ct)
    {
        if (group.LeaderDeviceId is null) return;

        var leader = _deviceManager.GetDevice(group.LeaderDeviceId);
        if (leader is null || leader.Info.Status != ConnectionStatus.Connected) return;

        DeviceState? state;
        try { state = await leader.GetStateAsync(ct); }
        catch { return; }

        var tasks = group.DeviceIds
            .Where(id => id != group.LeaderDeviceId)
            .Select(id => _deviceManager.GetDevice(id))
            .Where(d => d?.Info.Status == ConnectionStatus.Connected)
            .Select(d => SafeSetColorAsync(d!, state.Color, ct));

        await Task.WhenAll(tasks);
    }

    private static async Task SafeSetColorAsync(IRgbDevice device, RgbColor color, CancellationToken ct)
    {
        try { await device.SetColorAsync(color, ct); } catch { }
    }

    public void StopSync() => _cts?.Cancel();

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}
