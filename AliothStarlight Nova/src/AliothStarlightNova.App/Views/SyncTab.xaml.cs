using AliothStarlightNova.App.ViewModels;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AliothStarlightNova.App.Views;

public sealed partial class SyncTab : UserControl
{
    public SyncTab()
    {
        InitializeComponent();
        var syncService = App.Services.GetRequiredService<ISyncService>();
        var deviceManager = App.Services.GetRequiredService<DeviceManager>();
        var logger = App.Services.GetRequiredService<ILogger<SyncTabViewModel>>();
        DataContext = new SyncTabViewModel(syncService, deviceManager, logger);
    }
}
