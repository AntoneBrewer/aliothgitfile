using AliothStarlightNova.App.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AliothStarlightNova.App.Views;

public sealed partial class DevicesTab : UserControl
{
    public BrandPageViewModel? ViewModel => DataContext as BrandPageViewModel;

    public DevicesTab()
    {
        InitializeComponent();
        BrightnessSlider.Minimum = 0;
        BrightnessSlider.Maximum = 100;
        DataContextChanged += (_, _) => Bindings.Update();
    }
}
