using System.Globalization;

namespace AliothStarlightNova.Core.Models;

public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static readonly RgbColor White = new(255, 255, 255);
    public static readonly RgbColor Black = new(0, 0, 0);
    public static readonly RgbColor Red = new(255, 0, 0);
    public static readonly RgbColor Green = new(0, 255, 0);
    public static readonly RgbColor Blue = new(0, 0, 255);

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    public static RgbColor FromHex(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            byte r = byte.Parse(hex[..2], NumberStyles.HexNumber);
            byte g = byte.Parse(hex[2..4], NumberStyles.HexNumber);
            byte b = byte.Parse(hex[4..6], NumberStyles.HexNumber);
            return new RgbColor(r, g, b);
        }
        throw new ArgumentException($"Invalid hex color: {hex}");
    }

    public (double H, double S, double V) ToHsv()
    {
        double r = R / 255.0, g = G / 255.0, b = B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        double h = 0, s = max == 0 ? 0 : delta / max, v = max;

        if (delta > 0)
        {
            if (max == r)      h = 60 * (((g - b) / delta) % 6);
            else if (max == g) h = 60 * (((b - r) / delta) + 2);
            else               h = 60 * (((r - g) / delta) + 4);
            if (h < 0) h += 360;
        }

        return (h, s, v);
    }

    public static RgbColor FromHsv(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
        double r, g, b;
        int sector = (int)(h / 60);
        (r, g, b) = sector switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x)
        };
        return new RgbColor((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }

    /// <summary>Approximate RGB for a color temperature in Kelvin (1000–40000K).</summary>
    public static RgbColor FromTemperature(int kelvin)
    {
        double temp = kelvin / 100.0;
        double r, g, b;

        r = temp <= 66 ? 255 : 329.698727446 * Math.Pow(temp - 60, -0.1332047592);

        g = temp <= 66
            ? 99.4708025861 * Math.Log(temp) - 161.1195681661
            : 288.1221695283 * Math.Pow(temp - 60, -0.0755148492);

        if (temp >= 66) b = 255;
        else if (temp <= 19) b = 0;
        else b = 138.5177312231 * Math.Log(temp - 10) - 305.0447927307;

        return new RgbColor(
            (byte)Math.Clamp(r, 0, 255),
            (byte)Math.Clamp(g, 0, 255),
            (byte)Math.Clamp(b, 0, 255));
    }

    /// <summary>Convert to CIE xy chromaticity for Hue API.</summary>
    public (double x, double y) ToCieXy()
    {
        double r = Linearize(R / 255.0);
        double g = Linearize(G / 255.0);
        double b = Linearize(B / 255.0);

        double X = r * 0.664511 + g * 0.154324 + b * 0.162028;
        double Y = r * 0.283881 + g * 0.668433 + b * 0.047685;
        double Z = r * 0.000088 + g * 0.072310 + b * 0.986039;
        double sum = X + Y + Z;
        if (sum == 0) return (0, 0);
        return (X / sum, Y / sum);

        static double Linearize(double c) =>
            c > 0.04045 ? Math.Pow((c + 0.055) / 1.055, 2.4) : c / 12.92;
    }

    public override string ToString() => ToHex();
}
