using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Services;

namespace Plugin.EightBitDo;

public sealed class EightBitDoPlugin : OpenRgbPluginBase
{
    public override string BrandId => "8bitdo";
    public override string DisplayName => "8BitDo";
    public override string IconPath => "Assets/8bitdo.png";
    public override BrandCategory Category => BrandCategory.Peripherals;
    protected override string VendorFilter => "8BitDo";
}
