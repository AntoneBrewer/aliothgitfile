using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Interfaces;

public interface ISyncService
{
    IReadOnlyList<SyncGroup> SyncGroups { get; }
    bool IsSyncing { get; }
    SyncGroup CreateSyncGroup(string name, IEnumerable<string> deviceIds, string? leaderDeviceId = null);
    void UpdateSyncGroup(SyncGroup group);
    void RemoveSyncGroup(string groupId);
    Task StartSyncAsync(CancellationToken ct = default);
    void StopSync();
    event EventHandler<SyncGroup>? SyncGroupChanged;
}
