using AliothStarlightNova.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AliothStarlightNova.App.Controls;

public sealed partial class SceneCard : UserControl
{
    public static readonly DependencyProperty SceneProperty =
        DependencyProperty.Register(nameof(Scene), typeof(Scene), typeof(SceneCard),
            new PropertyMetadata(null, OnSceneChanged));

    public Scene? Scene
    {
        get => (Scene?)GetValue(SceneProperty);
        set => SetValue(SceneProperty, value);
    }

    public event EventHandler<Scene>? ApplyRequested;

    public SceneCard() => InitializeComponent();

    private static void OnSceneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SceneCard card && e.NewValue is Scene scene)
        {
            card.SceneName.Text = scene.Name;
            card.DeviceCount.Text = $"{scene.Devices.Count} device{(scene.Devices.Count != 1 ? "s" : "")}";
        }
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (Scene is not null)
            ApplyRequested?.Invoke(this, Scene);
    }
}
