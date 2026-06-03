using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Helpers;

/// <summary>Helper conversions between RgbColor and various API color formats.</summary>
public static class ColorConversion
{
    /// <summary>Convert RgbColor to Nanoleaf HSB (hue 0-360, sat 0-100, bright 0-100).</summary>
    public static (int Hue, int Saturation, int Brightness) ToNanoleafHsb(RgbColor color)
    {
        var (h, s, v) = color.ToHsv();
        return ((int)Math.Round(h), (int)Math.Round(s * 100), (int)Math.Round(v * 100));
    }

    /// <summary>Convert RgbColor to Govee color value (0xRRGGBB integer).</summary>
    public static int ToGoveeColorInt(RgbColor color)
        => (color.R << 16) | (color.G << 8) | color.B;

    /// <summary>Scale a 0-100 brightness to a 0-255 byte.</summary>
    public static byte BrightnessToBytes(int brightness)
        => (byte)(Math.Clamp(brightness, 0, 100) * 255 / 100);

    /// <summary>Scale a 0-255 byte to 0-100 int.</summary>
    public static int BytesToBrightness(byte b) => b * 100 / 255;

    /// <summary>Blend two colors by a factor 0.0 (a) to 1.0 (b).</summary>
    public static RgbColor Blend(RgbColor a, RgbColor b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return new RgbColor(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));
    }
}
