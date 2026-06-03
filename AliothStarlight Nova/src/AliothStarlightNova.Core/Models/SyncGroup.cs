namespace AliothStarlightNova.Core.Models;

public sealed class SyncGroup
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public required string Name { get; set; }
    public string? LeaderDeviceId { get; set; }
    public List<string> DeviceIds { get; init; } = [];
    public bool IsActive { get; set; } = true;
}
