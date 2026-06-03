using H.NotifyIcon;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Serilog;

namespace AliothStarlightNova.App.Services;

public sealed class TrayIconService : IDisposable
{
    private TaskbarIcon? _trayIcon;
    private Window? _mainWindow;

    public void Initialize(Window mainWindow)
    {
        _mainWindow = mainWindow;

        _trayIcon = new TaskbarIcon
        {
            ToolTipText = "AliothStarlight Nova",
        };

        TrySetIconSource();

        // Context menu
        var menu = new MenuFlyout();
        AddMenuItem(menu, "Show / Hide", ToggleWindow);
        menu.Items.Add(new MenuFlyoutSeparator());
        AddMenuItem(menu, "All Lights Off", AllLightsOff);
        menu.Items.Add(new MenuFlyoutSeparator());
        AddMenuItem(menu, "Settings", OpenSettings);
        AddMenuItem(menu, "Exit", ExitApp);
        _trayIcon.ContextFlyout = menu;
    }

    private void TrySetIconSource()
    {
        try
        {
            _trayIcon!.IconSource = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(
                new Uri("ms-appx:///Assets/Icons/app-icon.png"));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Tray icon asset is unavailable; continuing without a custom tray icon.");
        }
    }

    private static void AddMenuItem(MenuFlyout menu, string label, Action handler)
    {
        var item = new MenuFlyoutItem { Text = label };
        item.Click += (_, _) => handler();
        menu.Items.Add(item);
    }

    private void ToggleWindow()
    {
        if (_mainWindow is null) return;

        if (_mainWindow.AppWindow.IsVisible)
            _mainWindow.AppWindow.Hide();
        else
            _mainWindow.Activate();
    }

    private static void AllLightsOff()
    {
        var dm = App.Services.GetService(typeof(Core.Services.DeviceManager))
            as Core.Services.DeviceManager;
        _ = dm?.SetAllPowerAsync(false);
    }

    private static void OpenSettings()
    {
        App.Services.GetRequiredService<NavigationService>()
            .NavigateTo(typeof(Views.SettingsPage));
        App.MainWindow?.Activate();
    }

    private static void ExitApp()
    {
        Application.Current.Exit();
    }

    public void Dispose() => _trayIcon?.Dispose();
}
