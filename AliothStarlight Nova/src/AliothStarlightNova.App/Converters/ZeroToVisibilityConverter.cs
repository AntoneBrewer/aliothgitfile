using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace AliothStarlightNova.App.Converters;

/// <summary>Shows Collapsed when value == 0, Visible otherwise (or inverted with "Inverse" parameter).</summary>
public sealed class ZeroToVisibilityConverter : IValueConverter
{
    public bool Inverse { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        bool isZero = value is int i && i == 0 || value is double d && d == 0;
        bool inverse = Inverse || (parameter is string s && s == "Inverse");
        return (isZero ^ inverse) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotImplementedException();
}
