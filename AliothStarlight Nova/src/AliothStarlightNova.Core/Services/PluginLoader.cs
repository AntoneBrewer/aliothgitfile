using System.Reflection;
using System.Runtime.Loader;
using AliothStarlightNova.Core.Helpers;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AliothStarlightNova.Core.Services;

public sealed class PluginLoader : IPluginLoader, IDisposable
{
    private readonly IServiceProvider _services;
    private readonly ILogger<PluginLoader> _logger;
    private readonly string _pluginsDirectory;
    private readonly List<LoadedPlugin> _loaded = [];

    public event EventHandler<string>? PluginLoadFailed;

    public PluginLoader(IServiceProvider services, ILogger<PluginLoader> logger,
        ISettingsService settings)
    {
        _services = services;
        _logger = logger;

        var configuredDirectory = settings.Settings.PluginsDirectory;
        var defaultDirectory = Path.Combine(AppContext.BaseDirectory, "Plugins");

        if (!string.IsNullOrWhiteSpace(configuredDirectory) && Directory.Exists(configuredDirectory))
        {
            _pluginsDirectory = configuredDirectory;
        }
        else
        {
            _pluginsDirectory = defaultDirectory;
            if (!string.IsNullOrWhiteSpace(configuredDirectory))
            {
                _logger.LogWarning("Configured plugins directory not found: {Dir}. Falling back to {Fallback}",
                    configuredDirectory, defaultDirectory);
            }
        }
    }

    public async Task<IReadOnlyList<IRgbPlugin>> LoadAllPluginsAsync(CancellationToken ct = default)
    {
        if (!Directory.Exists(_pluginsDirectory))
        {
            _logger.LogWarning("Plugins directory not found: {Dir}", _pluginsDirectory);
            return [];
        }

        var plugins = new List<IRgbPlugin>();

        foreach (var dir in Directory.GetDirectories(_pluginsDirectory))
        {
            ct.ThrowIfCancellationRequested();
            var manifestPath = Path.Combine(dir, "plugin.json");
            if (!File.Exists(manifestPath)) continue;

            try
            {
                var manifest = await JsonHelper.DeserializeFileAsync<PluginManifest>(manifestPath, ct);
                if (manifest is null || !manifest.IsEnabled) continue;

                var dllPath = Path.Combine(dir, manifest.AssemblyName + ".dll");
                if (!File.Exists(dllPath))
                {
                    _logger.LogWarning("Plugin DLL not found: {Dll}", dllPath);
                    continue;
                }

                var alc = new PluginAssemblyLoadContext(dllPath);
                var assembly = alc.LoadFromAssemblyPath(Path.GetFullPath(dllPath));
                var pluginType = assembly.GetType(manifest.PluginTypeName);

                if (pluginType is null || !typeof(IRgbPlugin).IsAssignableFrom(pluginType))
                {
                    _logger.LogError("Type {Type} is not a valid IRgbPlugin", manifest.PluginTypeName);
                    alc.Unload();
                    continue;
                }

                var plugin = (IRgbPlugin)ActivatorUtilities.CreateInstance(_services, pluginType);
                _loaded.Add(new LoadedPlugin(manifest, plugin, alc));
                plugins.Add(plugin);
                _logger.LogInformation("Loaded plugin: {Brand} v{Version}", manifest.DisplayName, manifest.Version);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load plugin from {Dir}", dir);
                PluginLoadFailed?.Invoke(this, Path.GetFileName(dir));
            }
        }

        return plugins.AsReadOnly();
    }

    public IReadOnlyList<PluginManifest> GetLoadedManifests()
        => _loaded.Select(p => p.Manifest).ToList().AsReadOnly();

    public Task UnloadPluginAsync(string brandId)
    {
        var entry = _loaded.Find(p => p.Manifest.BrandId == brandId);
        if (entry is null) return Task.CompletedTask;

        entry.Plugin.Dispose();
        entry.Context.Unload();
        _loaded.Remove(entry);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        foreach (var entry in _loaded)
        {
            try { entry.Plugin.Dispose(); } catch { /* best effort */ }
        }
    }

    private sealed class PluginAssemblyLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;

        public PluginAssemblyLoadContext(string pluginPath) : base(isCollectible: true)
            => _resolver = new AssemblyDependencyResolver(pluginPath);

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            // Keep shared app contracts/types in the default load context so type identity matches.
            if (string.Equals(assemblyName.Name, "AliothStarlightNova.Core", StringComparison.Ordinal))
            {
                return null;
            }

            var path = _resolver.ResolveAssemblyToPath(assemblyName);
            return path is not null ? LoadFromAssemblyPath(path) : null;
        }
    }

    private sealed record LoadedPlugin(
        PluginManifest Manifest,
        IRgbPlugin Plugin,
        AssemblyLoadContext Context);
}
