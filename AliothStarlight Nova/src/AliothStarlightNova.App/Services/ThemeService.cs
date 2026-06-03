using AliothStarlightNova.Core.Interfaces;
using Microsoft.UI.Xaml;

namespace AliothStarlightNova.App.Services;

public sealed class ThemeService
{
    private readonly ISettingsService _settings;

    public ThemeService(ISettingsService settings)
    {
        _settings = settings;
    }

    public ElementTheme CurrentTheme => _settings.Settings.Theme switch
    {
        "Light"  => ElementTheme.Light,
        "Dark"   => ElementTheme.Dark,
        _        => ElementTheme.Default
    };

    public void ApplyTheme(FrameworkElement root)
    {
        root.RequestedTheme = CurrentTheme;
    }

    public async Task SetThemeAsync(string theme, FrameworkElement root)
    {
        _settings.Settings.Theme = theme;
        ApplyTheme(root);
        await _settings.SaveAsync();
    }
}
