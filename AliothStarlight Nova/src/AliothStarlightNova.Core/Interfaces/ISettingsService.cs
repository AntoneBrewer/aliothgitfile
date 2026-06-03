using AliothStarlightNova.Core.Models;

namespace AliothStarlightNova.Core.Interfaces;

public interface ISettingsService
{
    AppSettings Settings { get; }
    Task LoadAsync(CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
    event EventHandler<AppSettings>? SettingsChanged;
}
