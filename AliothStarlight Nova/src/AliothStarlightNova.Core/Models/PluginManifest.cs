using AliothStarlightNova.Core.Enums;
using System.Text.Json.Serialization;

namespace AliothStarlightNova.Core.Models;

public sealed class PluginManifest
{
    public required string BrandId { get; init; }
    public required string DisplayName { get; init; }
    public required string AssemblyName { get; init; }
    [JsonPropertyName("typeName")]
    public required string PluginTypeName { get; init; }
    public string Version { get; init; } = "1.0.0";
    public string Author { get; init; } = "AliothStarlight";
    [JsonPropertyName("iconPath")]
    public string? IconFile { get; init; }
    public BrandCategory Category { get; init; }
    public string? Description { get; init; }
    public bool IsEnabled { get; set; } = true;
}
