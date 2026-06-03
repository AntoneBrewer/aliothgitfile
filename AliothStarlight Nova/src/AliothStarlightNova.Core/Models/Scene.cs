namespace AliothStarlightNova.Core.Models;

public sealed class Scene
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailPath { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public List<SceneDevice> Devices { get; init; } = [];
}

public sealed class SceneDevice
{
    public required string DeviceId { get; init; }
    public required string BrandId { get; init; }
    public RgbColor? Color { get; init; }
    public EffectPreset? Effect { get; init; }
    public int? Brightness { get; init; }
    public int? ColorTemperatureKelvin { get; init; }
    public IReadOnlyList<RgbColor>? ZoneColors { get; init; }
}
