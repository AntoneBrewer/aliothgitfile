using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using OpenRGB.NET;
using OpenRGB.NET.Enums;

namespace AliothStarlightNova.Core.Services;

/// <summary>
/// Base class for all OpenRGB-backed brand plugins.
/// Connects to OpenRGB server, filters devices by vendor name, and exposes them.
/// </summary>
public abstract class OpenRgbPluginBase : IRgbPlugin
{
    private OpenRGBClient? _client;
    private readonly List<OpenRgbDeviceWrapper> _devices = [];

    public abstract string BrandId { get; }
    public abstract string DisplayName { get; }
    public abstract string IconPath { get; }
    public virtual BrandCategory Category => BrandCategory.PcComponents;
    public bool HasStore => false;
    public Uri? StoreUri => null;
    public string? SettingsTemplateKey => null;

    /// <summary>Primary substring to match against OpenRGB device name/description.</summary>
    protected abstract string VendorFilter { get; }

    /// <summary>Optional additional substrings for vendors that use varied model naming.</summary>
    protected virtual IReadOnlyList<string> VendorFilters => [VendorFilter];

    public event EventHandler<DeviceListChangedEventArgs>? DevicesChanged;

    public virtual Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
        => Task.CompletedTask;

    public virtual async Task<IReadOnlyList<IRgbDevice>> DiscoverDevicesAsync(CancellationToken ct = default)
    {
        _devices.Clear();
        try
        {
            _client ??= new OpenRGBClient("localhost", 6742, $"AliothStarlight-{BrandId}");
            await Task.Run(() => _client.Connect(), ct);

            int count = _client.GetControllerCount();
            for (int i = 0; i < count; i++)
            {
                var dev = _client.GetControllerData(i);
                if (!MatchesVendor(dev))
                    continue;

                _devices.Add(new OpenRgbDeviceWrapper(_client, dev, i, BrandId));
            }
        }
        catch
        {
            // OpenRGB server not running — silently skip
        }

        DevicesChanged?.Invoke(this, new DeviceListChangedEventArgs(GetDevices()));
        return _devices.AsReadOnly();
    }

    private bool MatchesVendor(OpenRGBDevice dev)
    {
        foreach (var filter in VendorFilters)
        {
            if (string.IsNullOrWhiteSpace(filter))
                continue;

            if (dev.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                (dev.Description?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
            {
                return true;
            }
        }

        return false;
    }

    public IReadOnlyList<IRgbDevice> GetDevices() => _devices.AsReadOnly();

    public void Dispose()
    {
        foreach (var d in _devices) d.Dispose();
        _client?.Disconnect();
        _client = null;
    }
}

internal sealed class OpenRgbDeviceWrapper : IRgbDevice, IDisposable
{
    private readonly OpenRGBClient _client;
    private readonly OpenRGBDevice _dev;
    private readonly int _index;

    public DeviceInfo Info { get; }
    public IRgbDeviceCapabilities Capabilities { get; }

    public OpenRgbDeviceWrapper(OpenRGBClient client, OpenRGBDevice dev, int index, string brandId)
    {
        _client = client;
        _dev = dev;
        _index = index;

        var dtype = dev.Type switch
        {
            OpenRGBDeviceType.Motherboard => DeviceType.Motherboard,
            OpenRGBDeviceType.Dram        => DeviceType.Ram,
            OpenRGBDeviceType.Gpu         => DeviceType.Gpu,
            OpenRGBDeviceType.Keyboard    => DeviceType.Keyboard,
            OpenRGBDeviceType.Mouse       => DeviceType.Mouse,
            OpenRGBDeviceType.Headset     => DeviceType.Headset,
            _                             => DeviceType.Other
        };

        Info = new DeviceInfo($"{brandId}_{index}_{dev.Name}", dev.Name, dtype, brandId);
        Info.Status = ConnectionStatus.Connected;

        Capabilities = new OpenRgbCapabilities(dev.Zones.Length);
    }

    public Task ConnectAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task SetColorAsync(RgbColor color, CancellationToken ct = default)
    {
        var colors = Enumerable.Repeat(
            new OpenRGBColor(color.R, color.G, color.B), _dev.Leds.Length).ToArray();
        _client.UpdateLeds(_index, colors);
        return Task.CompletedTask;
    }

    public Task SetBrightnessAsync(int percent, CancellationToken ct = default) => Task.CompletedTask;
    public Task SetPowerAsync(bool on, CancellationToken ct = default) => Task.CompletedTask;
    public Task SetEffectAsync(string effectName, CancellationToken ct = default) => Task.CompletedTask;
    public Task<DeviceState> GetStateAsync(CancellationToken ct = default) => Task.FromResult(new DeviceState());

    public Task SetZoneColorAsync(int zone, RgbColor color, CancellationToken ct = default)
    {
        if (zone < 0 || zone >= _dev.Zones.Length) return Task.CompletedTask;

        // Build full LED array, preserving current colors, then overwrite the zone's LEDs
        int offset = 0;
        for (int i = 0; i < zone; i++) offset += (int)_dev.Zones[i].LedCount;

        var allColors = _dev.Colors
            .Select(c => new OpenRGBColor(c.Red, c.Green, c.Blue))
            .ToArray();
        var zoneColor = new OpenRGBColor(color.R, color.G, color.B);
        int ledCount = (int)_dev.Zones[zone].LedCount;
        for (int i = offset; i < offset + ledCount && i < allColors.Length; i++)
            allColors[i] = zoneColor;

        _client.UpdateLeds(_index, allColors);
        return Task.CompletedTask;
    }

    public Task SetZoneColorsAsync(IReadOnlyList<RgbColor> colors, CancellationToken ct = default)
    {
        var mapped = colors.Select(c => new OpenRGBColor(c.R, c.G, c.B)).ToArray();
        _client.UpdateLeds(_index, mapped);
        return Task.CompletedTask;
    }

    public void Dispose() { }
}

internal sealed class OpenRgbCapabilities : IRgbDeviceCapabilities
{
    public bool SupportsColor => true;
    public bool SupportsBrightness => false;
    public bool SupportsColorTemperature => false;
    public bool SupportsEffects => false;
    public bool SupportsMultiZone => ZoneCount > 0;
    public bool SupportsPower => false;
    public int ZoneCount { get; }
    public IReadOnlyList<EffectType> SupportedEffects => [];
    public int? MinColorTemperatureKelvin => null;
    public int? MaxColorTemperatureKelvin => null;

    public OpenRgbCapabilities(int zoneCount) => ZoneCount = zoneCount;
}
