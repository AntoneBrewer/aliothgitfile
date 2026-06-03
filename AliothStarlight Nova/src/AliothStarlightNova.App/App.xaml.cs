using AliothStarlightNova.App.Services;
using AliothStarlightNova.App.ViewModels;
using AliothStarlightNova.App.Views;
using AliothStarlightNova.Core.Interfaces;
using AliothStarlightNova.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Serilog;
using Serilog.Extensions.Logging;
using Serilog.Sinks.File;
using System.IO;

namespace AliothStarlightNova.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        Services = ConfigureServices();
        InitializeComponent();

        // Start API service in background
        Task.Run(() =>
        {
            var apiService = Services.GetService<ApiService>();
            apiService?.Start();
        });

        UnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    public static void ReportException(Exception ex, string context)
    {
        Log.Error(ex, "Unhandled exception in {Context}", context);
    }

    private static IServiceProvider ConfigureServices()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var logDir = Path.Combine(appData, "AliothStarlightNova", "Logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(logDir, "app-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();

        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        var services = new ServiceCollection();

        // Configuration & Logging
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(b => b.AddSerilog(dispose: true));

        // Core services
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IPluginLoader, PluginLoader>();
        services.AddSingleton<DeviceManager>();
        services.AddSingleton<ISceneManager, SceneManager>();
        services.AddSingleton<ISyncService, SyncService>();

        // App services
        services.AddSingleton<NavigationService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<TrayIconService>();
        services.AddSingleton<PageService>();
        services.AddSingleton<ApiService>();

        // ViewModels
        services.AddTransient<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<BrandPageViewModel>();
        services.AddTransient<SyncTabViewModel>();
        services.AddTransient<StoreViewModel>();
        services.AddTransient<SettingsViewModel>();

        return services.BuildServiceProvider();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            // Load settings first (other services depend on it)
            var settingsService = Services.GetRequiredService<ISettingsService>();
            await settingsService.LoadAsync();

            MainWindow = new MainWindow();
            MainWindow.Activate();

            // Init device system async (non-blocking)
            _ = Task.Run(async () =>
            {
                try
                {
                    var deviceManager = Services.GetRequiredService<DeviceManager>();
                    await deviceManager.InitializeAsync();
                    await deviceManager.DiscoverAllDevicesAsync();

                    var sceneManager = Services.GetRequiredService<ISceneManager>();
                    await sceneManager.LoadScenesAsync();
                }
                catch (Exception ex)
                {
                    ReportException(ex, "Background initialization");
                }
            });
        }
        catch (Exception ex)
        {
            ReportException(ex, "App launch");
            throw;
        }
    }

    private void OnUnhandledException(object sender, global::Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        ReportException(e.Exception, "UI thread");
        e.Handled = true;
    }

    private void OnCurrentDomainUnhandledException(object sender, global::System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            ReportException(ex, "AppDomain");
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        ReportException(e.Exception, "TaskScheduler");
        e.SetObserved();
    }
}
