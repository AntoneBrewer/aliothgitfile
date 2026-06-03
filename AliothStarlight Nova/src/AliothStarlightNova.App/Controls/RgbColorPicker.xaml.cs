using AliothStarlightNova.Core.Models;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AliothStarlightNova.App.Controls;

public sealed partial class RgbColorPicker : UserControl
{
    private bool _updating;

    public static readonly DependencyProperty SelectedColorProperty =
        DependencyProperty.Register(nameof(SelectedColor), typeof(RgbColor),
            typeof(RgbColorPicker), new PropertyMetadata(new RgbColor(255, 0, 0), OnColorChanged));

    public RgbColor SelectedColor
    {
        get => (RgbColor)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public event EventHandler<RgbColor>? ColorChanged;

    public RgbColorPicker()
    {
        InitializeComponent();

        ConfigureSlider(RedSlider, 0, 255, 1);
        ConfigureSlider(GreenSlider, 0, 255, 1);
        ConfigureSlider(BlueSlider, 0, 255, 1);
        ConfigureSlider(TempSlider, 2000, 6500, 100);

        SyncUiFromColor(SelectedColor);
        TempSlider.Value = 2700;
        TempLabel.Text = $"{(int)TempSlider.Value} K";
    }

    private static void ConfigureSlider(Slider slider, double minimum, double maximum, double stepFrequency)
    {
        slider.Minimum = minimum;
        slider.Maximum = maximum;
        slider.StepFrequency = stepFrequency;
    }

    private static void OnColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RgbColorPicker picker)
            picker.SyncUiFromColor((RgbColor)e.NewValue);
    }

    private void SyncUiFromColor(RgbColor c)
    {
        if (_updating) return;
        _updating = true;
        try
        {
            RedSlider.Value = c.R;
            GreenSlider.Value = c.G;
            BlueSlider.Value = c.B;
            RedBox.Value = c.R;
            GreenBox.Value = c.G;
            BlueBox.Value = c.B;
            HexBox.Text = $"{c.R:X2}{c.G:X2}{c.B:X2}";
            UpdatePreview(c);
        }
        finally { _updating = false; }
    }

    private void UpdatePreview(RgbColor c)
    {
        ColorPreview.Background = new SolidColorBrush(
            Windows.UI.Color.FromArgb(255, c.R, c.G, c.B));
    }

    private void SetColor(byte r, byte g, byte b)
    {
        if (_updating) return;
        var c = new RgbColor(r, g, b);
        SelectedColor = c;
        ColorChanged?.Invoke(this, c);
    }

    private void RedSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => SetColor((byte)RedSlider.Value, (byte)GreenSlider.Value, (byte)BlueSlider.Value);

    private void GreenSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => SetColor((byte)RedSlider.Value, (byte)GreenSlider.Value, (byte)BlueSlider.Value);

    private void BlueSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => SetColor((byte)RedSlider.Value, (byte)GreenSlider.Value, (byte)BlueSlider.Value);

    private void RedBox_ValueChanged(Microsoft.UI.Xaml.Controls.NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (!double.IsNaN(args.NewValue))
            SetColor((byte)args.NewValue, (byte)GreenSlider.Value, (byte)BlueSlider.Value);
    }

    private void GreenBox_ValueChanged(Microsoft.UI.Xaml.Controls.NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (!double.IsNaN(args.NewValue))
            SetColor((byte)RedSlider.Value, (byte)args.NewValue, (byte)BlueSlider.Value);
    }

    private void BlueBox_ValueChanged(Microsoft.UI.Xaml.Controls.NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (!double.IsNaN(args.NewValue))
            SetColor((byte)RedSlider.Value, (byte)GreenSlider.Value, (byte)args.NewValue);
    }

    private void HexBox_TextChanged(object sender, TextChangedEventArgs e) { /* apply on button */ }

    private void HexApply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var c = RgbColor.FromHex("#" + HexBox.Text.TrimStart('#'));
            SelectedColor = c;
            ColorChanged?.Invoke(this, c);
        }
        catch { /* invalid hex, ignore */ }
    }

    private void TempSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => TempLabel.Text = $"{(int)TempSlider.Value} K";

    private void TempApply_Click(object sender, RoutedEventArgs e)
    {
        var c = RgbColor.FromTemperature((int)TempSlider.Value);
        SelectedColor = c;
        ColorChanged?.Invoke(this, c);
    }

    private void TempPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out var k))
        {
            TempSlider.Value = k;
            var c = RgbColor.FromTemperature(k);
            SelectedColor = c;
            ColorChanged?.Invoke(this, c);
        }
    }
}
