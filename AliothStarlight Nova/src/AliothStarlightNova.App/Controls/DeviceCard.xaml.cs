using AliothStarlightNova.Core.Interfaces;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AliothStarlightNova.App.Controls;

public sealed partial class DeviceCard : UserControl
{
    public static readonly DependencyProperty DeviceProperty =
        DependencyProperty.Register(nameof(Device), typeof(IRgbDevice), typeof(DeviceCard),
            new PropertyMetadata(null, OnDeviceChanged));

    public IRgbDevice? Device
    {
        get => (IRgbDevice?)GetValue(DeviceProperty);
        set => SetValue(DeviceProperty, value);
    }

    public DeviceCard() => InitializeComponent();

    private static void OnDeviceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DeviceCard card && e.NewValue is IRgbDevice device)
            card.BindDevice(device);
    }

    private void BindDevice(IRgbDevice device)
    {
        DeviceName.Text = device.Info.Name;
        UpdateStatus(device.Info.Status);
        device.Info.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(device.Info.Status))
                DispatcherQueue.TryEnqueue(() => UpdateStatus(device.Info.Status));
        };
    }

    private void UpdateStatus(Core.Enums.ConnectionStatus status)
    {
        var (color, text) = status switch
        {
            Core.Enums.ConnectionStatus.Connected => (Colors.LimeGreen, "Online"),
            Core.Enums.ConnectionStatus.Connecting => (Colors.Orange, "Connecting…"),
            Core.Enums.ConnectionStatus.Error => (Colors.OrangeRed, "Error"),
            _ => (Colors.Gray, "Offline")
        };
        StatusDot.Fill = new SolidColorBrush(color);
        StatusText.Text = text;
    }

    private async void PowerSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Device is not null)
                await Device.SetPowerAsync(PowerSwitch.IsOn);
        }
        catch (Exception ex)
        {
            App.ReportException(ex, "Device power toggle");
        }
    }
}
