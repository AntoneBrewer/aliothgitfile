using AliothStarlightNova.App.Services;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;

namespace AliothStarlightNova.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly ThemeService _themeService;
    private readonly IPluginLoader _pluginLoader;

    [ObservableProperty] private string _theme;
    [ObservableProperty] private bool _useMicaBackdrop;
    [ObservableProperty] private bool _runAtStartup;
    [ObservableProperty] private bool _minimizeToTray;
    [ObservableProperty] private bool _autoDiscoverDevices;
    [ObservableProperty] private string? _goveeApiKey;
    [ObservableProperty] private string? _hueBridgeIp;
    [ObservableProperty] private string? _hueApplicationKey;
    [ObservableProperty] private string _appVersion = "1.0.0";

    public ObservableCollection<PluginManifest> Plugins { get; } = [];

    // Aliases used by SettingsPage code-behind
    public int ThemeIndex => Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
    public bool UseMica { get => UseMicaBackdrop; set => UseMicaBackdrop = value; }
    public bool StartWithWindows { get => RunAtStartup; set => RunAtStartup = value; }
    public bool StartMinimized { get => MinimizeToTray; set => MinimizeToTray = value; }

    public string PluginDirectory { get; } =
        Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", "Plugins");

    public SettingsViewModel(ISettingsService settingsService, ThemeService themeService,
        IPluginLoader pluginLoader)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _pluginLoader = pluginLoader;

        var s = settingsService.Settings;
        _theme = s.Theme;
        _useMicaBackdrop = s.UseMicaBackdrop;
        _runAtStartup = s.RunAtStartup;
        _minimizeToTray = s.MinimizeToTray;
        _autoDiscoverDevices = s.AutoDiscoverDevices;
        _goveeApiKey = s.GoveeApiKey;
        _hueBridgeIp = s.HueBridgeIp;
        _hueApplicationKey = s.HueApplicationKey;

        foreach (var m in pluginLoader.GetLoadedManifests())
            Plugins.Add(m);
    }

    public Task LoadAsync() => Task.CompletedTask; // settings already loaded in ctor

    public void SetThemeAsync(string theme)
    {
        Theme = theme;

        if (App.MainWindow?.Content is FrameworkElement root)
            _themeService.ApplyTheme(root);

        _ = SaveAsync();
    }

    public async Task LinkHueBridgeAsync(string ip)
    {
        if (string.IsNullOrWhiteSpace(ip)) return;
        HueBridgeIp = ip;
        await SaveAsync();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var s = _settingsService.Settings;
        s.Theme = Theme;
        s.UseMicaBackdrop = UseMicaBackdrop;
        s.RunAtStartup = RunAtStartup;
        s.MinimizeToTray = MinimizeToTray;
        s.AutoDiscoverDevices = AutoDiscoverDevices;
        s.GoveeApiKey = GoveeApiKey;
        s.HueBridgeIp = HueBridgeIp;
        s.HueApplicationKey = HueApplicationKey;
        await _settingsService.SaveAsync();
    }
}
