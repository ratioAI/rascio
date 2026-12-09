using System.Globalization;
using Rascio.App.Core.Formatting;
using Rascio.App.Graphics;

namespace Rascio.App.Converters;

/// <summary>Score-Ampel: gruen, hellgruen, gelb, rot.</summary>
public sealed class RatingToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Palette.Rating(value is ScoreRating rating ? rating : ScoreRating.Poor);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Farbe je Ereignistyp. Mit Parameter "bg" die blasse Variante fuer den Chip-Hintergrund.</summary>
public sealed class EventTypeColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var color = Palette.EventType(value as string);
        return parameter as string == "bg" ? color.WithAlpha(0.18f) : color;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class IsNotNullConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string s ? !string.IsNullOrWhiteSpace(s) : value is not null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>Bortle 1 bis 9 auf den Picker-Index 0 bis 8 und zurueck.</summary>
public sealed class BortleIndexConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int bortle ? bortle - 1 : 3;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int index && index >= 0 ? index + 1 : 4;
}
