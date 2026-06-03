using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AliothStarlightNova.App.Controls;

public sealed partial class StatCard : UserControl
{
    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(StatCard),
            new PropertyMetadata("\uE700", (d, e) => ((StatCard)d).IconElement.Glyph = (string)e.NewValue));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(StatCard),
            new PropertyMetadata("0", (d, e) => ((StatCard)d).ValueText.Text = (string)e.NewValue));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(StatCard),
            new PropertyMetadata("Label", (d, e) => ((StatCard)d).LabelText.Text = (string)e.NewValue));

    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public StatCard() => InitializeComponent();
}
