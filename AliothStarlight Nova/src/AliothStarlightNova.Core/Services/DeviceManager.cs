using System.Collections.Concurrent;
using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using Microsoft.Extensions.Logging;

namespace AliothStarlightNova.Core.Services;

public sealed class DeviceManager : IDisposable
{
    private readonly IServiceProvider _services;
    private readonly IPluginLoader _pluginLoader;
    private readonly ILogger<DeviceManager> _logger;
    private readonly ConcurrentDictionary<string, IRgbPlugin> _plugins = new();
    private readonly ConcurrentDictionary<string, IRgbDevice> _devices = new();

    public IReadOnlyDictionary<string, IRgbPlugin> Plugins => _plugins;
    public IReadOnlyDictionary<string, IRgbDevice> Devices => _devices;
    public IEnumerable<IRgbPlugin> AllPlugins => _plugins.Values;

    public event EventHandler<IRgbDevice>? DeviceAdded;
    public event EventHandler<IRgbDevice>? DeviceRemoved;
    public event EventHandler<IRgbDevice>? DeviceStateChanged;
    public event EventHandler? PluginsLoaded;

    public DeviceManager(IServiceProvider services, IPluginLoader pluginLoader, ILogger<DeviceManager> logger)
    {
        _services = services;
        _pluginLoader = pluginLoader;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        var plugins = await _pluginLoader.LoadAllPluginsAsync(ct);

        foreach (var plugin in plugins)
        {
            try
            {
                await plugin.InitializeAsync(_services, ct);
                _plugins[plugin.BrandId] = plugin;
                plugin.DevicesChanged += OnPluginDevicesChanged;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Initialization failed for plugin {Brand}", plugin.BrandId);
            }
        }

        PluginsLoaded?.Invoke(this, EventArgs.Empty);
        _logger.LogInformation("Loaded {Count} plugins", _plugins.Count);
    }

    public async Task DiscoverAllDevicesAsync(CancellationToken ct = default)
    {
        if (_plugins.IsEmpty)
        {
            _logger.LogInformation("No plugins initialized yet. Initializing before discovery.");
            await InitializeAsync(ct);
        }

        var tasks = _plugins.Values.Select(p => DiscoverForPluginAsync(p, ct));
        await Task.WhenAll(tasks);
        _logger.LogInformation("Discovery complete. {Count} devices found", _devices.Count);
    }

    public async Task DiscoverForPluginAsync(string brandId, CancellationToken ct = default)
    {
        if (!_plugins.TryGetValue(brandId, out var plugin))
        {
            _logger.LogInformation("Plugin {Brand} is not initialized. Initializing before plugin discovery.", brandId);
            await InitializeAsync(ct);
            _plugins.TryGetValue(brandId, out plugin);
        }

        if (plugin is not null)
            await DiscoverForPluginAsync(plugin, ct);
    }

    private async Task DiscoverForPluginAsync(IRgbPlugin plugin, CancellationToken ct)
    {
        try
        {
            var devices = await plugin.DiscoverDevicesAsync(ct);
            foreach (var device in devices)
            {
                if (_devices.TryAdd(device.Info.Id, device))
                {
                    DeviceAdded?.Invoke(this, device);
                }
                else
                {
                    DeviceStateChanged?.Invoke(this, device);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Discovery failed for plugin {Brand}", plugin.BrandId);
        }
    }

    public IRgbPlugin? GetPlugin(string brandId)
        => _plugins.GetValueOrDefault(brandId);

    public IEnumerable<IRgbDevice> GetDevicesByBrand(string brandId)
        => _devices.Values.Where(d => d.Info.BrandId == brandId);

    public IRgbDevice? GetDevice(string deviceId)
        => _devices.GetValueOrDefault(deviceId);

    public async Task SetAllColorAsync(RgbColor color, CancellationToken ct = default)
    {
        var tasks = _devices.Values
            .Where(d => d.Info.Status == ConnectionStatus.Connected && d.Capabilities.SupportsColor)
            .Select(d => SafeSetColorAsync(d, color, ct));
        await Task.WhenAll(tasks);
    }

    public async Task SetAllPowerAsync(bool on, CancellationToken ct = default)
    {
        var tasks = _devices.Values
            .Where(d => d.Info.Status == ConnectionStatus.Connected && d.Capabilities.SupportsPower)
            .Select(d => SafeSetPowerAsync(d, on, ct));
        await Task.WhenAll(tasks);
    }

    private static async Task SafeSetColorAsync(IRgbDevice device, RgbColor color, CancellationToken ct)
    {
        try { await device.SetColorAsync(color, ct); }
        catch { /* device errors are non-fatal for broadcast */ }
    }

    private static async Task SafeSetPowerAsync(IRgbDevice device, bool on, CancellationToken ct)
    {
        try { await device.SetPowerAsync(on, ct); }
        catch { }
    }

    private void OnPluginDevicesChanged(object? sender, DeviceListChangedEventArgs e)
    {
        foreach (var device in e.Devices)
        {
            if (_devices.TryAdd(device.Info.Id, device))
            {
                DeviceAdded?.Invoke(this, device);
            }
            else
            {
                DeviceStateChanged?.Invoke(this, device);
            }
        }
    }

    public void Dispose()
    {
        foreach (var device in _devices.Values)
        {
            try { device.Dispose(); } catch { }
            DeviceRemoved?.Invoke(this, device);
        }
    }
}
