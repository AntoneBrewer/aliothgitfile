using AliothStarlightNova.Core.Helpers;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using Microsoft.Extensions.Logging;

namespace AliothStarlightNova.Core.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly ILogger<SettingsService> _logger;
    private readonly string _settingsPath;

    public AppSettings Settings { get; private set; } = new();
    public event EventHandler<AppSettings>? SettingsChanged;

    public SettingsService(ILogger<SettingsService> logger)
    {
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _settingsPath = Path.Combine(appData, "AliothStarlightNova", "settings.json");
    }

    public async Task LoadAsync(CancellationToken ct = default)
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                Settings = await JsonHelper.DeserializeFileAsync<AppSettings>(_settingsPath, ct)
                           ?? new AppSettings();
                _logger.LogInformation("Settings loaded from {Path}", _settingsPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings; using defaults");
            Settings = new AppSettings();
        }
    }

    public async Task SaveAsync(CancellationToken ct = default)
    {
        try
        {
            await JsonHelper.SerializeFileAsync(_settingsPath, Settings, ct);
            SettingsChanged?.Invoke(this, Settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }
}
