using AliothStarlightNova.Core.Enums;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI;

namespace AliothStarlightNova.App.Converters;

public sealed class StatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var color = value is ConnectionStatus s ? s switch
        {
            ConnectionStatus.Connected => Colors.LimeGreen,
            ConnectionStatus.Connecting => Colors.Orange,
            ConnectionStatus.Error => Colors.OrangeRed,
            _ => Colors.Gray
        } : Colors.Gray;
        return new SolidColorBrush(color);
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotImplementedException();
}
