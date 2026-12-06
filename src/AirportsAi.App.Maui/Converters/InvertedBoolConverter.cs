using System.Globalization;

namespace AirportsAi.App.Maui.Converters;

/// <summary>
/// True for false and false for true, for showing one control while another is hidden.
/// </summary>
public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}
