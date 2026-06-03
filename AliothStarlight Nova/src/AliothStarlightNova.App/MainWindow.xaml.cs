using AliothStarlightNova.App.Services;
using AliothStarlightNova.App.Views;
using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Helpers;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using AliothStarlightNova.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AliothStarlightNova.App;

public sealed partial class MainWindow : Window
{
    private readonly NavigationService _navigationService;
    private readonly DeviceManager _deviceManager;
    private readonly IPluginLoader _pluginLoader;
    private readonly ISettingsService _settingsService;
    private readonly DispatcherQueue _dispatcher;

    public MainWindow()
    {
        InitializeComponent();
        _navigationService = App.Services.GetRequiredService<NavigationService>();
        _deviceManager = App.Services.GetRequiredService<DeviceManager>();
        _pluginLoader = App.Services.GetRequiredService<IPluginLoader>();
        _settingsService = App.Services.GetRequiredService<ISettingsService>();
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        _deviceManager.PluginsLoaded += OnPluginsLoaded;
        _navigationService.Frame = ContentFrame;

        // Mica backdrop for Windows 11 Fluent Design
        TrySetMicaBackdrop();

        // Window sizing
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1400, 900));
        Title = "AliothStarlight Nova";

        // Wire up tray icon
        var trayService = App.Services.GetRequiredService<TrayIconService>();
        trayService.Initialize(this);
    }

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            BuildNavigationMenu();
            // Navigate to dashboard on startup
            NavView.SelectedItem = NavView.MenuItems.OfType<NavigationViewItem>()
                .FirstOrDefault(i => (string?)i.Tag == "dashboard");
            _navigationService.NavigateTo(typeof(DashboardPage));
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "NavigationView loaded");
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        try
        {
            if (args.IsSettingsSelected)
            {
                _navigationService.NavigateTo(typeof(SettingsPage));
                return;
            }

            if (args.SelectedItem is not NavigationViewItem item) return;
            var tag = item.Tag as string;
            if (string.IsNullOrWhiteSpace(tag))
                return;

            if (tag.StartsWith("store:", StringComparison.OrdinalIgnoreCase))
            {
                var brandId = tag["store:".Length..];
                _navigationService.NavigateTo(typeof(StorePage), brandId);
                return;
            }

            var page = tag switch
            {
                "dashboard" => typeof(DashboardPage),
                "store" => typeof(StorePage),
                "streamdeck-store" => typeof(StorePage),
                "scenes" => typeof(ScenesPage),
                _ => typeof(BrandPage)
            };

            if (page == typeof(StorePage) && tag == "streamdeck-store")
                _navigationService.NavigateTo(page, "streamdeck");
            else if (page == typeof(BrandPage))
                _navigationService.NavigateTo(page, tag);
            else
                _navigationService.NavigateTo(page);
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Navigation selection changed");
        }
    }

    private void OnPluginsLoaded(object? sender, EventArgs e)
        => _dispatcher.TryEnqueue(BuildNavigationMenu);

    private void BuildNavigationMenu()
    {
        var selectedTag = (NavView.SelectedItem as NavigationViewItem)?.Tag as string;
        NavView.MenuItems.Clear();

        NavView.MenuItems.Add(CreateNavItem("Dashboard", "dashboard", "\uE80F"));
        NavView.MenuItems.Add(new NavigationViewItemSeparator());

        var manifests = GetNavigationManifests();
        var grouped = manifests
            .GroupBy(m => m.Category)
            .OrderBy(g => GetCategoryOrder(g.Key))
            .ToList();

        foreach (var group in grouped)
        {
            NavView.MenuItems.Add(new NavigationViewItemHeader { Content = GetCategoryHeader(group.Key) });

            foreach (var manifest in group.OrderBy(m => m.DisplayName))
            {
                NavView.MenuItems.Add(CreateNavItem(
                    manifest.DisplayName,
                    manifest.BrandId,
                    GetCategoryGlyph(group.Key)));

                if (manifest.BrandId == "razer")
                {
                    NavView.MenuItems.Add(CreateNavItem(
                        "Razer Gaming Room",
                        "razer-gaming-room",
                        "\uE7F4"));
                }
            }

            NavView.MenuItems.Add(new NavigationViewItemSeparator());
        }

        NavView.MenuItems.Add(new NavigationViewItemHeader { Content = "Store" });
        NavView.MenuItems.Add(CreateNavItem("App Web Store", "store", "\uE719"));
        NavView.MenuItems.Add(CreateNavItem("Stream Deck App Store", "streamdeck-store", "\uE719"));

        var storeUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "https://marketplace.elgato.com/",
            "https://marketplace.elgato.com/stream-deck"
        };

        foreach (var plugin in _deviceManager.AllPlugins
            .Where(p => p.HasStore && p.StoreUri is not null)
            .OrderBy(p => p.DisplayName))
        {
            if (!storeUrls.Add(plugin.StoreUri!.ToString()))
                continue;

            NavView.MenuItems.Add(CreateNavItem(
                $"{plugin.DisplayName} Store",
                $"store:{plugin.BrandId}",
                "\uE719"));
        }

        if (!string.IsNullOrWhiteSpace(selectedTag))
        {
            NavView.SelectedItem = NavView.MenuItems.OfType<NavigationViewItem>()
                .FirstOrDefault(i => (string?)i.Tag == selectedTag);
        }
    }

    private IReadOnlyList<PluginManifest> GetNavigationManifests()
    {
        var manifests = _pluginLoader.GetLoadedManifests()
            .ToDictionary(m => m.BrandId, StringComparer.OrdinalIgnoreCase);

        var pluginsDirectory = _settingsService.Settings.PluginsDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "Plugins");

        if (!Directory.Exists(pluginsDirectory))
            return manifests.Values.ToList();

        foreach (var dir in Directory.GetDirectories(pluginsDirectory))
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath))
                continue;

            try
            {
                var manifest = JsonHelper.Deserialize<PluginManifest>(File.ReadAllText(manifestPath));
                if (manifest is null || !manifest.IsEnabled)
                    continue;

                manifests.TryAdd(manifest.BrandId, manifest);
            }
            catch
            {
                // best effort: skip malformed plugin manifests in navigation list
            }
        }

        return manifests.Values.ToList();
    }

    private static NavigationViewItem CreateNavItem(string content, string tag, string glyph)
        => new()
        {
            Content = content,
            Tag = tag,
            Icon = new FontIcon { Glyph = glyph }
        };

    private static int GetCategoryOrder(BrandCategory category)
        => category switch
        {
            BrandCategory.SmartLights => 0,
            BrandCategory.PcComponents => 1,
            BrandCategory.Peripherals => 2,
            BrandCategory.Streaming => 3,
            _ => 99
        };

    private static string GetCategoryHeader(BrandCategory category)
        => category switch
        {
            BrandCategory.SmartLights => "Smart Lights",
            BrandCategory.PcComponents => "PC Components",
            BrandCategory.Peripherals => "Peripherals",
            BrandCategory.Streaming => "Streaming",
            _ => "Devices"
        };

    private static string GetCategoryGlyph(BrandCategory category)
        => category switch
        {
            BrandCategory.SmartLights => "\uE781",
            BrandCategory.PcComponents => "\uE950",
            BrandCategory.Peripherals => "\uE7FC",
            BrandCategory.Streaming => "\uE720",
            _ => "\uE968"
        };

    private void TrySetMicaBackdrop()
    {
        if (MicaController.IsSupported())
        {
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
        }
    }
}
