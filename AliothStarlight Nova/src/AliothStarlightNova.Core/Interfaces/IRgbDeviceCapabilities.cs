using AliothStarlightNova.Core.Enums;

namespace AliothStarlightNova.Core.Interfaces;

public interface IRgbDeviceCapabilities
{
    bool SupportsColor { get; }
    bool SupportsBrightness { get; }
    bool SupportsColorTemperature { get; }
    bool SupportsEffects { get; }
    bool SupportsMultiZone { get; }
    bool SupportsPower { get; }
    int ZoneCount { get; }
    IReadOnlyList<EffectType> SupportedEffects { get; }
    int? MinColorTemperatureKelvin { get; }
    int? MaxColorTemperatureKelvin { get; }
}
