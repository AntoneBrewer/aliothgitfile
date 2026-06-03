using AliothStarlightNova.App.Services;
using AliothStarlightNova.App.ViewModels;
using AliothStarlightNova.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System.Diagnostics;

namespace AliothStarlightNova.App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; }

    public SettingsPage()
    {
        InitializeComponent();
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        try
        {
            base.OnNavigatedTo(e);
            await ViewModel.LoadAsync();
            SyncUi();
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Settings page navigation");
        }
    }

    private void SyncUi()
    {
        // Theme
        ThemeCombo.SelectedIndex = ViewModel.ThemeIndex;

        // Toggles
        MicaSwitch.IsOn = ViewModel.UseMica;
        StartupSwitch.IsOn = ViewModel.StartWithWindows;
        StartMinimizedSwitch.IsOn = ViewModel.StartMinimized;

        // API
        GoveeKeyBox.Password = ViewModel.GoveeApiKey;
        HueBridgeIpBox.Text = ViewModel.HueBridgeIp;

        // Plugin dir
        PluginDirText.Text = ViewModel.PluginDirectory;

        // Plugins list
        PluginsList.ItemsSource = ViewModel.Plugins;
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (ThemeCombo.SelectedItem is ComboBoxItem item)
                ViewModel.SetThemeAsync(item.Tag?.ToString() ?? "Default");
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Theme selection changed");
        }
    }

    private void MicaSwitch_Toggled(object sender, RoutedEventArgs e)
        => ViewModel.UseMica = MicaSwitch.IsOn;

    private void StartupSwitch_Toggled(object sender, RoutedEventArgs e)
        => ViewModel.StartWithWindows = StartupSwitch.IsOn;

    private void StartMinimizedSwitch_Toggled(object sender, RoutedEventArgs e)
        => ViewModel.StartMinimized = StartMinimizedSwitch.IsOn;

    private void GoveeKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
        => ViewModel.GoveeApiKey = GoveeKeyBox.Password;

    private async void LinkHueBridge_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.LinkHueBridgeAsync(HueBridgeIpBox.Text.Trim());
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Hue bridge link");
        }
    }

    private void OpenPluginDir_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Directory.Exists(ViewModel.PluginDirectory))
                Process.Start("explorer.exe", ViewModel.PluginDirectory);
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Open plugin directory");
        }
    }
}
