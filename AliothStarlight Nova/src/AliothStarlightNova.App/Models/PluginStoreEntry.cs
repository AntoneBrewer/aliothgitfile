using CommunityToolkit.Mvvm.ComponentModel;

namespace AliothStarlightNova.App.Models;

public sealed partial class PluginStoreEntry : ObservableObject
{
    public PluginStoreEntry(string brandId, string displayName, string? description, string? version, string sourcePath, bool isInstalled)
    {
        BrandId = brandId;
        DisplayName = displayName;
        Description = description;
        Version = version;
        SourcePath = sourcePath;
        _isInstalled = isInstalled;
    }

    public string BrandId { get; }
    public string DisplayName { get; }
    public string? Description { get; }
    public string? Version { get; }
    public string SourcePath { get; }

    [ObservableProperty]
    private bool _isInstalled;
}
