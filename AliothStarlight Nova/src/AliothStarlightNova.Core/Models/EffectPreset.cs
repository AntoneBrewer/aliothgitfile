using AliothStarlightNova.Core.Enums;

namespace AliothStarlightNova.Core.Models;

public sealed class EffectPreset
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public required string Name { get; init; }
    public EffectType Type { get; init; }
    public RgbColor PrimaryColor { get; init; } = RgbColor.White;
    public RgbColor? SecondaryColor { get; init; }
    public int SpeedMs { get; init; } = 1000;
    public int Brightness { get; init; } = 100;
    public bool Reverse { get; init; }
    public bool IsBuiltIn { get; init; }
    public string? Description { get; init; }
}
