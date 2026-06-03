using AliothStarlightNova.Core.Enums;

namespace AliothStarlightNova.Core.Models;

public sealed class DeviceState
{
    public bool IsOn { get; init; }
    public RgbColor Color { get; init; }
    public int Brightness { get; init; }          // 0–100
    public int? ColorTemperatureKelvin { get; init; }
    public EffectPreset? ActiveEffect { get; init; }
    public IReadOnlyList<RgbColor>? ZoneColors { get; init; }
    public ConnectionStatus Status { get; init; }
    public DateTimeOffset LastUpdated { get; init; } = DateTimeOffset.UtcNow;
}
