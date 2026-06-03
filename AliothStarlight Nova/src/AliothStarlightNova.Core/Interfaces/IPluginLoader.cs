using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Interfaces;

public interface IPluginLoader
{
    Task<IReadOnlyList<IRgbPlugin>> LoadAllPluginsAsync(CancellationToken ct = default);
    IReadOnlyList<PluginManifest> GetLoadedManifests();
    Task UnloadPluginAsync(string brandId);
    event EventHandler<string>? PluginLoadFailed;
}
