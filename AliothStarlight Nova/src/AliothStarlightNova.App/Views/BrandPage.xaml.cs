using AliothStarlightNova.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace AliothStarlightNova.App.Views;

public sealed partial class BrandPage : Page
{
    public BrandPageViewModel ViewModel { get; }

    public BrandPage()
    {
        ViewModel = App.Services.GetRequiredService<BrandPageViewModel>();
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is string brandId)
            ViewModel.LoadBrand(brandId);
    }
}
