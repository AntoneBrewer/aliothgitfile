namespace AliothStarlightNova.Core.Models;

public sealed class AppSettings
{
    public string Theme { get; set; } = "System";         // Light | Dark | System
    public bool UseMicaBackdrop { get; set; } = true;
    public bool RunAtStartup { get; set; } = false;
    public bool StartMinimized { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool AutoDiscoverDevices { get; set; } = true;
    public int DiscoveryIntervalSeconds { get; set; } = 30;
    public string? PluginsDirectory { get; set; }
    public string? ScenesDirectory { get; set; }
    public string? GoveeApiKey { get; set; }
    public string? HueBridgeIp { get; set; }
    public string? HueApplicationKey { get; set; }
    public List<string> DisabledPlugins { get; set; } = [];
    public List<SyncGroup> SyncGroups { get; set; } = [];
}
