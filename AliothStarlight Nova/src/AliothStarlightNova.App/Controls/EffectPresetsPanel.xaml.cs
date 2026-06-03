using AliothStarlightNova.Core.Enums;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;

namespace AliothStarlightNova.App.Controls;

public sealed class EffectItem
{
    public string Name { get; set; } = string.Empty;
    public EffectType Effect { get; set; }
    public string Glyph { get; set; } = string.Empty;

    public EffectItem()
    {
    }

    public EffectItem(string name, EffectType effect, string glyph)
    {
        Name = name;
        Effect = effect;
        Glyph = glyph;
    }
}

public sealed partial class EffectPresetsPanel : UserControl
{
    public static readonly DependencyProperty SupportsEffectsProperty =
        DependencyProperty.Register(nameof(SupportsEffects), typeof(bool), typeof(EffectPresetsPanel),
            new PropertyMetadata(true, (d, e) =>
            {
                var p = (EffectPresetsPanel)d;
                p.UnsupportedBar.IsOpen = !(bool)e.NewValue;
                p.EffectsGrid.IsEnabled = (bool)e.NewValue;
            }));

    public bool SupportsEffects
    {
        get => (bool)GetValue(SupportsEffectsProperty);
        set => SetValue(SupportsEffectsProperty, value);
    }

    public event EventHandler<EffectType>? EffectSelected;
    public event EventHandler<int>? SpeedChanged;

    public ObservableCollection<EffectItem> Effects { get; } = new(
    [
        new("Static",        EffectType.Static,        "\uE771"),
        new("Breathing",     EffectType.Breathing,     "\uE8C8"),
        new("Rainbow",       EffectType.Rainbow,       "\uE706"),
        new("Wave",          EffectType.Wave,          "\uE8EA"),
        new("Spectrum",      EffectType.SpectrumCycle,  "\uE7B3"),
        new("Pulse",         EffectType.Pulse,         "\uE9B9"),
        new("Strobe",        EffectType.Strobe,        "\uE945"),
        new("Comet",         EffectType.Comet,         "\uE753"),
        new("Aurora",        EffectType.Aurora,        "\uEB52"),
        new("Starlight",     EffectType.Starlight,     "\uE8B4"),
    ]);

    public EffectPresetsPanel()
    {
        InitializeComponent();
        SpeedSlider.Minimum = 1;
        SpeedSlider.Maximum = 10;
        SpeedSlider.StepFrequency = 1;
        SpeedSlider.Value = 5;
        EffectsGrid.ItemsSource = Effects;
    }

    private void EffectsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EffectsGrid.SelectedItem is EffectItem item)
        {
            var isAnimated = item.Effect != EffectType.Static;
            SpeedPanel.Visibility = isAnimated ? Visibility.Visible : Visibility.Collapsed;
            EffectSelected?.Invoke(this, item.Effect);
        }
    }

    private void SpeedSlider_ValueChanged(object sender,
        Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        => SpeedChanged?.Invoke(this, (int)e.NewValue);
}
