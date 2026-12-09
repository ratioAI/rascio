using Rascio.App.Core.Formatting;

namespace Rascio.App.Graphics;

/// <summary>Farben fuer gezeichnete Controls und Converter. Gleiche Werte wie Colors.xaml.</summary>
public static class Palette
{
    public static readonly Color Text = Color.FromArgb("#E6E9F2");
    public static readonly Color Muted = Color.FromArgb("#8A93B0");
    public static readonly Color SurfaceRaised = Color.FromArgb("#1E2640");

    /// <summary>Score-Ampel: gruen, hellgruen, gelb, rot.</summary>
    public static Color Rating(ScoreRating rating) => rating switch
    {
        ScoreRating.Excellent => Color.FromArgb("#34D399"),
        ScoreRating.Good => Color.FromArgb("#A3E635"),
        ScoreRating.Moderate => Color.FromArgb("#FBBF24"),
        _ => Color.FromArgb("#F87171"),
    };

    /// <summary>Eigene Farbe je Ereignistyp im Weltraum-Kalender.</summary>
    public static Color EventType(string? type) => type switch
    {
        "MeteorShower" => Color.FromArgb("#C4A1FF"),
        "RocketLaunch" => Color.FromArgb("#FB923C"),
        "FullMoon" or "NewMoon" => Color.FromArgb("#CBD5E1"),
        "LunarEclipse" or "SolarEclipse" => Color.FromArgb("#F9A8D4"),
        "Opposition" => Color.FromArgb("#FBBF24"),
        "Season" => Color.FromArgb("#34D399"),
        _ => Color.FromArgb("#7C9CFF"),
    };
}
