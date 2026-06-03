using AliothStarlightNova.Core.Enums;
using AliothStarlightNova.Core.Helpers;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Models;
using Microsoft.Extensions.Logging;

namespace AliothStarlightNova.Core.Services;

public sealed class SceneManager : ISceneManager
{
    private readonly DeviceManager _deviceManager;
    private readonly ILogger<SceneManager> _logger;
    private readonly string _scenesDirectory;
    private readonly List<Scene> _scenes = [];

    public IReadOnlyList<Scene> Scenes => _scenes.AsReadOnly();
    public event EventHandler? ScenesChanged;

    public SceneManager(DeviceManager deviceManager, ILogger<SceneManager> logger,
        ISettingsService settings)
    {
        _deviceManager = deviceManager;
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _scenesDirectory = settings.Settings.ScenesDirectory
            ?? Path.Combine(appData, "AliothStarlightNova", "Scenes");
    }

    public async Task LoadScenesAsync(CancellationToken ct = default)
    {
        _scenes.Clear();
        if (!Directory.Exists(_scenesDirectory)) { Directory.CreateDirectory(_scenesDirectory); return; }

        foreach (var file in Directory.GetFiles(_scenesDirectory, "*.json"))
        {
            try
            {
                var scene = await JsonHelper.DeserializeFileAsync<Scene>(file, ct);
                if (scene is not null) _scenes.Add(scene);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load scene from {File}", file);
            }
        }

        ScenesChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task SaveSceneAsync(Scene scene, CancellationToken ct = default)
    {
        scene.ModifiedAt = DateTime.UtcNow;
        var path = Path.Combine(_scenesDirectory, $"{scene.Id}.json");
        await JsonHelper.SerializeFileAsync(path, scene, ct);

        var existing = _scenes.FindIndex(s => s.Id == scene.Id);
        if (existing >= 0) _scenes[existing] = scene;
        else _scenes.Add(scene);

        ScenesChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task DeleteSceneAsync(string sceneId, CancellationToken ct = default)
    {
        var path = Path.Combine(_scenesDirectory, $"{sceneId}.json");
        if (File.Exists(path)) File.Delete(path);
        _scenes.RemoveAll(s => s.Id == sceneId);
        ScenesChanged?.Invoke(this, EventArgs.Empty);
        await Task.CompletedTask;
    }

    public async Task ApplySceneAsync(Scene scene, CancellationToken ct = default)
    {
        foreach (var sd in scene.Devices)
        {
            var device = _deviceManager.GetDevice(sd.DeviceId);
            if (device is null || device.Info.Status != ConnectionStatus.Connected) continue;

            try
            {
                if (sd.ZoneColors is not null)
                    await device.SetZoneColorsAsync(sd.ZoneColors, ct);
                else if (sd.Color.HasValue)
                    await device.SetColorAsync(sd.Color.Value, ct);

                if (sd.Effect is not null)
                    await device.SetEffectAsync(sd.Effect.Name, ct);

                if (sd.Brightness.HasValue)
                    await device.SetBrightnessAsync(sd.Brightness.Value, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to apply scene to device {Id}", sd.DeviceId);
            }
        }
    }

    public Scene CaptureCurrentScene(string name)
    {
        var scene = new Scene { Name = name };

        foreach (var (_, device) in _deviceManager.Devices)
        {
            if (device.Info.Status != ConnectionStatus.Connected) continue;

            scene.Devices.Add(new SceneDevice
            {
                DeviceId = device.Info.Id,
                BrandId = device.Info.BrandId
            });
        }

        return scene;
    }
}
