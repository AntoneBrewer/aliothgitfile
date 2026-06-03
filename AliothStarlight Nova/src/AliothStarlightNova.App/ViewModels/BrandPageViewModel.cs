using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Helpers;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using AliothStarlightNova.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using System.Collections.ObjectModel;

namespace AliothStarlightNova.App.ViewModels;

public sealed partial class BrandPageViewModel : ObservableObject
{
    private readonly DeviceManager _deviceManager;
    private readonly ISettingsService _settingsService;
    private readonly DispatcherQueue _dispatcher;

    [ObservableProperty] private string _brandId = "";
    [ObservableProperty] private string _brandDisplayName = "";
    [ObservableProperty] private string _brandIcon = "";
    [ObservableProperty] private int _deviceCount;
    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private IRgbDevice? _selectedDevice;
    [ObservableProperty] private RgbColor _selectedColor = RgbColor.White;
    [ObservableProperty] private int _brightness = 100;
    [ObservableProperty] private int _colorTemperature = 4000;
    [ObservableProperty] private EffectPreset? _selectedEffect;
    [ObservableProperty] private bool _isConnecting;

    public ObservableCollection<IRgbDevice> Devices { get; } = [];
    public ObservableCollection<EffectPreset> AvailableEffects { get; } = [];

    public bool HasSelectedDevice => SelectedDevice is not null;
    public bool SupportsTemperature => SelectedDevice?.Capabilities.SupportsColorTemperature ?? false;
    public bool HasZones => (SelectedDevice?.Capabilities.ZoneCount ?? 0) > 1;

    public BrandPageViewModel(DeviceManager deviceManager, ISettingsService settingsService)
    {
        _deviceManager = deviceManager;
        _settingsService = settingsService;
        _dispatcher = DispatcherQueue.GetForCurrentThread();

        PopulateEffectPresets();
    }

    private static string ResolvePluginBrandId(string brandId)
        => brandId switch
        {
            "razer-gaming-room" => "razer",
            _ => brandId
        };

    public void LoadBrand(string brandId)
    {
        BrandId = brandId;

        var resolvedBrandId = ResolvePluginBrandId(brandId);
        var plugin = _deviceManager.GetPlugin(resolvedBrandId);
        var manifest = GetPluginManifest(resolvedBrandId);

        BrandDisplayName = brandId == "razer-gaming-room"
            ? "Razer Gaming Room"
            : plugin?.DisplayName ?? manifest?.DisplayName ?? brandId;
        BrandIcon = plugin?.IconPath ?? manifest?.IconFile ?? "";

        Devices.Clear();
        foreach (var device in _deviceManager.GetDevicesByBrand(resolvedBrandId))
            Devices.Add(device);

        DeviceCount = Devices.Count;
        SelectedDevice = Devices.FirstOrDefault();
    }

    private PluginManifest? GetPluginManifest(string brandId)
    {
        var pluginsDirectory = _settingsService.Settings.PluginsDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "Plugins");

        if (!Directory.Exists(pluginsDirectory))
            return null;

        foreach (var dir in Directory.GetDirectories(pluginsDirectory))
        {
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath))
                continue;

            try
            {
                var manifest = JsonHelper.Deserialize<PluginManifest>(File.ReadAllText(manifestPath));
                if (manifest is not null && string.Equals(manifest.BrandId, brandId, StringComparison.OrdinalIgnoreCase))
                    return manifest;
            }
            catch
            {
                // ignore malformed manifest and continue
            }
        }

        return null;
    }

    partial void OnSelectedDeviceChanged(IRgbDevice? value)
    {
        OnPropertyChanged(nameof(HasSelectedDevice));
        OnPropertyChanged(nameof(SupportsTemperature));
        OnPropertyChanged(nameof(HasZones));

        if (value is null) return;
        _ = LoadDeviceStateAsync(value);
    }

    private async Task LoadDeviceStateAsync(IRgbDevice device)
    {
        try
        {
            var state = await device.GetStateAsync();
            _dispatcher.TryEnqueue(() =>
            {
                SelectedColor = state.Color;
                Brightness = state.Brightness;
                if (state.ColorTemperatureKelvin.HasValue)
                    ColorTemperature = state.ColorTemperatureKelvin.Value;
            });
        }
        catch { /* device may not support GetState */ }
    }

    partial void OnSelectedColorChanged(RgbColor value)
        => _ = ApplyColorAsync(value);

    private async Task ApplyColorAsync(RgbColor color)
    {
        if (SelectedDevice is null) return;
        try { await SelectedDevice.SetColorAsync(color); } catch { }
    }

    partial void OnBrightnessChanged(int value)
        => _ = ApplyBrightnessAsync(value);

    private async Task ApplyBrightnessAsync(int value)
    {
        if (SelectedDevice is null || !SelectedDevice.Capabilities.SupportsBrightness) return;
        try { await SelectedDevice.SetBrightnessAsync(value); } catch { }
    }

    [RelayCommand]
    private async Task ConnectDeviceAsync()
    {
        if (SelectedDevice is null) return;
        IsConnecting = true;
        try { await SelectedDevice.ConnectAsync(); } catch { }
        IsConnecting = false;
    }

    [RelayCommand]
    private async Task DiscoverAsync()
    {
        await _deviceManager.DiscoverForPluginAsync(ResolvePluginBrandId(BrandId));
        LoadBrand(BrandId);
    }

    private void PopulateEffectPresets()
    {
        var builtIn = new[]
        {
            new EffectPreset { Name = "Static",         Type = EffectType.Static,       IsBuiltIn = true },
            new EffectPreset { Name = "Breathing",      Type = EffectType.Breathing,    IsBuiltIn = true },
            new EffectPreset { Name = "Rainbow",        Type = EffectType.Rainbow,      IsBuiltIn = true },
            new EffectPreset { Name = "Wave",           Type = EffectType.Wave,         IsBuiltIn = true },
            new EffectPreset { Name = "Spectrum Cycle", Type = EffectType.SpectrumCycle,IsBuiltIn = true },
            new EffectPreset { Name = "Pulse",          Type = EffectType.Pulse,        IsBuiltIn = true },
            new EffectPreset { Name = "Strobe",         Type = EffectType.Strobe,       IsBuiltIn = true },
            new EffectPreset { Name = "Comet",          Type = EffectType.Comet,        IsBuiltIn = true },
            new EffectPreset { Name = "Aurora",         Type = EffectType.Aurora,       IsBuiltIn = true },
            new EffectPreset { Name = "Starlight",      Type = EffectType.Starlight,    IsBuiltIn = true },
        };
        foreach (var e in builtIn) AvailableEffects.Add(e);
    }
}
