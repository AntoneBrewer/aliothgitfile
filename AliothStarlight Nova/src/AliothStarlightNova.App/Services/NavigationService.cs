using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace AliothStarlightNova.App.Services;

public sealed class NavigationService
{
    public Frame? Frame { get; set; }

    public bool CanGoBack => Frame?.CanGoBack ?? false;

    public void NavigateTo(Type pageType, object? parameter = null)
    {
        if (Frame is null) return;
        if (Frame.CurrentSourcePageType == pageType && parameter is null) return;
        Frame.Navigate(pageType, parameter);
    }

    public void GoBack()
    {
        if (Frame?.CanGoBack == true) Frame.GoBack();
    }

    public event NavigatedEventHandler? Navigated
    {
        add    { if (Frame != null) Frame.Navigated += value; }
        remove { if (Frame != null) Frame.Navigated -= value; }
    }
}
