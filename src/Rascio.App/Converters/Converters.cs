using System.Globalization;
using Rascio.App.Core.Formatting;

namespace Rascio.App.Converters;

/// <summary>Score-Ampel: gruen, hellgruen, gelb, rot.</summary>
public sealed class RatingToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ScoreRating.Excellent => Color.FromArgb("#34D399"),
        ScoreRating.Good => Color.FromArgb("#A3E635"),
        ScoreRating.Moderate => Color.FromArgb("#FBBF24"),
        _ => Color.FromArgb("#F87171"),
    };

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
