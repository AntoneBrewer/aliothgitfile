using AliothStarlightNova.App.Models;
using AliothStarlightNova.App.ViewModels;
using AliothStarlightNova.Core.Helpers;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using AliothStarlightNova.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System.Collections.ObjectModel;

namespace AliothStarlightNova.App.Views;

public sealed partial class StorePage : Page
{
    private const string ElgatoMarketplaceUrl = "https://marketplace.elgato.com/";
    private const string StreamDeckStoreUrl = "https://marketplace.elgato.com/stream-deck";

    public StoreViewModel ViewModel { get; }
    private readonly DeviceManager _deviceManager;
    private readonly ISettingsService _settingsService;
    private readonly List<StoreEntry> _storeEntries = [];
    public ObservableCollection<PluginStoreEntry> PluginStoreEntries { get; } = [];
    public string PluginStorePath { get; }
    private string PluginsPath { get; }

    public StorePage()
    {
        InitializeComponent();
        ViewModel = App.Services.GetRequiredService<StoreViewModel>();
        _deviceManager = App.Services.GetRequiredService<DeviceManager>();
        _settingsService = App.Services.GetRequiredService<ISettingsService>();

        PluginsPath = _settingsService.Settings.PluginsDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "Plugins");
        PluginStorePath = Path.Combine(AppContext.BaseDirectory, "PluginStore");
        Directory.CreateDirectory(PluginStorePath);
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        try
        {
            base.OnNavigatedTo(e);
            await StoreWebView.EnsureCoreWebView2Async();

            LoadStoreEntries();
            await LoadPluginStoreEntriesAsync();

            var target = e.Parameter as string;
            if (!string.IsNullOrWhiteSpace(target))
            {
                if (string.Equals(target, "streamdeck", StringComparison.OrdinalIgnoreCase))
                {
                    SelectStoreByUrl(StreamDeckStoreUrl);
                }
                else
                {
                    SelectStoreByBrand(target);
                }
            }

            if (StoreSelector.SelectedIndex < 0 && _storeEntries.Count > 0)
                StoreSelector.SelectedIndex = 0;

            NavigateToSelectedStore();
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Store page navigation");
        }
    }

    private void StoreWebView_NavigationStarting(Microsoft.UI.Xaml.Controls.WebView2 sender,
        Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs args)
    {
        LoadingRing.IsActive = true;
        ErrorPanel.Visibility = Visibility.Collapsed;
        AddressBar.Text = args.Uri;
    }

    private void StoreWebView_NavigationCompleted(Microsoft.UI.Xaml.Controls.WebView2 sender,
        Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs args)
    {
        LoadingRing.IsActive = false;
        if (!args.IsSuccess)
        {
            ErrorPanel.Visibility = Visibility.Visible;
            ErrorText.Text = $"Could not load the store. (Error {args.WebErrorStatus})";
        }
        BackBtn.IsEnabled = StoreWebView.CanGoBack;
        ForwardBtn.IsEnabled = StoreWebView.CanGoForward;
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (StoreWebView.CanGoBack)
                StoreWebView.GoBack();
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Store back navigation");
        }
    }

    private void ForwardBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (StoreWebView.CanGoForward)
                StoreWebView.GoForward();
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Store forward navigation");
        }
    }

    private void ReloadBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StoreWebView.Reload();
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Store reload");
        }
    }

    private void StoreSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (StoreWebView.CoreWebView2 is null)
                return;

            NavigateToSelectedStore();
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Store selector changed");
        }
    }

    private void NavigateToSelectedStore()
    {
        var selected = StoreSelector.SelectedItem as StoreEntry;
        var target = selected?.Url;
        if (string.IsNullOrWhiteSpace(target))
            target = ElgatoMarketplaceUrl;

        if (StoreWebView.Source?.AbsoluteUri == target)
            return;

        StoreWebView.CoreWebView2.Navigate(target);
    }

    private void LoadStoreEntries()
    {
        _storeEntries.Clear();
        var urls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddStoreEntry("Elgato Marketplace", ElgatoMarketplaceUrl, "elgato");
        AddStoreEntry("Stream Deck Store", StreamDeckStoreUrl, "streamdeck");

        foreach (var plugin in _deviceManager.AllPlugins
            .Where(p => p.HasStore && p.StoreUri is not null)
            .OrderBy(p => p.DisplayName))
        {
            AddStoreEntry($"{plugin.DisplayName} Store", plugin.StoreUri!.ToString(), plugin.BrandId);
        }

        StoreSelector.ItemsSource = null;
        StoreSelector.ItemsSource = _storeEntries;

        void AddStoreEntry(string name, string url, string? brandId)
        {
            if (!urls.Add(url)) return;
            _storeEntries.Add(new StoreEntry(name, url, brandId));
        }
    }

    private void SelectStoreByBrand(string brandId)
    {
        var entry = _storeEntries.FirstOrDefault(e =>
            string.Equals(e.BrandId, brandId, StringComparison.OrdinalIgnoreCase));
        if (entry is not null)
            StoreSelector.SelectedItem = entry;
    }

    private void SelectStoreByUrl(string url)
    {
        var entry = _storeEntries.FirstOrDefault(e =>
            string.Equals(e.Url, url, StringComparison.OrdinalIgnoreCase));
        if (entry is not null)
            StoreSelector.SelectedItem = entry;
    }

    private async Task LoadPluginStoreEntriesAsync()
    {
        PluginStoreEntries.Clear();

        var installed = await GetInstalledBrandIdsAsync();
        await EnsurePluginStoreSeededAsync();
        if (!Directory.Exists(PluginStorePath))
            return;

        foreach (var dir in Directory.GetDirectories(PluginStorePath))
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath))
                continue;

            var manifest = await JsonHelper.DeserializeFileAsync<PluginManifest>(manifestPath);
            if (manifest is null)
                continue;

            PluginStoreEntries.Add(new PluginStoreEntry(
                manifest.BrandId,
                manifest.DisplayName,
                manifest.Description,
                manifest.Version,
                dir,
                installed.Contains(manifest.BrandId)));
        }
    }

    private async Task<HashSet<string>> GetInstalledBrandIdsAsync()
    {
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(PluginsPath))
            return installed;

        foreach (var dir in Directory.GetDirectories(PluginsPath))
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath))
                continue;

            var manifest = await JsonHelper.DeserializeFileAsync<PluginManifest>(manifestPath);
            if (manifest?.BrandId is not null)
                installed.Add(manifest.BrandId);
        }

        return installed;
    }

    private async Task EnsurePluginStoreSeededAsync()
    {
        if (!Directory.Exists(PluginsPath))
            return;

        foreach (var dir in Directory.GetDirectories(PluginsPath))
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath))
                continue;

            var manifest = await JsonHelper.DeserializeFileAsync<PluginManifest>(manifestPath);
            if (manifest is null)
                continue;

            var targetDir = Path.Combine(PluginStorePath, Path.GetFileName(dir));
            if (Directory.Exists(targetDir))
                continue;

            CopyDirectory(dir, targetDir);
        }
    }

    private void GetNow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PluginStoreEntry entry })
            return;

        try
        {
            Directory.CreateDirectory(PluginsPath);
            var targetDir = Path.Combine(PluginsPath, Path.GetFileName(entry.SourcePath));
            CopyDirectory(entry.SourcePath, targetDir);
            entry.IsInstalled = true;
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Plugin store install");
        }
    }

    private static void CopyDirectory(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var dest = Path.Combine(targetDir, Path.GetFileName(file));
            File.Copy(file, dest, true);
        }

        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            var dest = Path.Combine(targetDir, Path.GetFileName(dir));
            CopyDirectory(dir, dest);
        }
    }

    private sealed record StoreEntry(string Name, string Url, string? BrandId);
}
