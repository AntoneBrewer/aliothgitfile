using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Interfaces;

public interface ISceneManager
{
    IReadOnlyList<Scene> Scenes { get; }
    Task LoadScenesAsync(CancellationToken ct = default);
    Task SaveSceneAsync(Scene scene, CancellationToken ct = default);
    Task DeleteSceneAsync(string sceneId, CancellationToken ct = default);
    Task ApplySceneAsync(Scene scene, CancellationToken ct = default);
    Scene CaptureCurrentScene(string name);
    event EventHandler? ScenesChanged;
}
