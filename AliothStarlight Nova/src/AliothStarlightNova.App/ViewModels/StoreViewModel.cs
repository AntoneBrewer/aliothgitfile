using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AliothStarlightNova.App.ViewModels;

public sealed partial class StoreViewModel : ObservableObject
{
    private const string ElgatoStoreUrl = "https://marketplace.elgato.com/";

    [ObservableProperty] private Uri _storeUri = new(ElgatoStoreUrl);
    [ObservableProperty] private string _currentUrl = ElgatoStoreUrl;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private bool _canGoForward;
    [ObservableProperty] private bool _isLoading;

    public Action? GoBackAction { get; set; }
    public Action? GoForwardAction { get; set; }
    public Action? RefreshAction { get; set; }

    [RelayCommand]
    private void GoBack() => GoBackAction?.Invoke();

    [RelayCommand]
    private void GoForward() => GoForwardAction?.Invoke();

    [RelayCommand]
    private void Refresh() => RefreshAction?.Invoke();
}
