using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Interfaces;

public interface IRgbDevice : IDisposable
{
    DeviceInfo Info { get; }
    IRgbDeviceCapabilities Capabilities { get; }

    Task ConnectAsync(CancellationToken ct = default);

    Task SetColorAsync(RgbColor color, CancellationToken ct = default);

    /// <param name="effectName">Effect name string, e.g. "Breathing", "Rainbow".</param>
    Task SetEffectAsync(string effectName, CancellationToken ct = default);

    Task SetBrightnessAsync(int percent, CancellationToken ct = default);
    Task SetPowerAsync(bool on, CancellationToken ct = default);
    Task<DeviceState> GetStateAsync(CancellationToken ct = default);

    /// <summary>Set color for a specific zone (0-based index).</summary>
    Task SetZoneColorAsync(int zoneIndex, RgbColor color, CancellationToken ct = default);

    /// <summary>Set all zone colors in one call.</summary>
    Task SetZoneColorsAsync(IReadOnlyList<RgbColor> colors, CancellationToken ct = default);
}
