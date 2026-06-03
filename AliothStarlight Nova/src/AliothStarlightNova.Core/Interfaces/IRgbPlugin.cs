using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Interfaces;

public interface IRgbPlugin : IDisposable
{
    /// <summary>Unique slug identifier (e.g. "nanoleaf", "corsair").</summary>
    string BrandId { get; }

    /// <summary>Human-readable brand name shown in the sidebar.</summary>
    string DisplayName { get; }

    /// <summary>Relative path to the brand icon asset.</summary>
    string IconPath { get; }

    /// <summary>Sidebar category group.</summary>
    BrandCategory Category { get; }

    /// <summary>Perform SDK/HTTP setup. Called once on app startup.</summary>
    Task InitializeAsync(IServiceProvider services, CancellationToken ct = default);

    /// <summary>Scan network or hardware bus for devices.</summary>
    Task<IReadOnlyList<IRgbDevice>> DiscoverDevicesAsync(CancellationToken ct = default);

    /// <summary>Currently known device list (populated after discovery).</summary>
    IReadOnlyList<IRgbDevice> GetDevices();

    /// <summary>Whether this plugin exposes a WebView2 store/marketplace.</summary>
    bool HasStore { get; }

    /// <summary>Store URL shown in StorePage WebView2 (only when HasStore is true).</summary>
    Uri? StoreUri { get; }

    /// <summary>Optional XAML DataTemplate key for per-brand settings UI.</summary>
    string? SettingsTemplateKey { get; }

    /// <summary>Raised whenever the device list changes.</summary>
    event EventHandler<DeviceListChangedEventArgs>? DevicesChanged;
}

public sealed class DeviceListChangedEventArgs(IReadOnlyList<IRgbDevice> devices) : EventArgs
{
    public IReadOnlyList<IRgbDevice> Devices { get; } = devices;
}
