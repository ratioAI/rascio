using System.Globalization;

namespace Rascio.Domain.Geo;

/// <summary>
/// Rasterzelle von 0,1 Grad (etwa 11 km). Alle Berechnungen und Caches laufen pro Zelle:
/// Nutzer in der Naehe teilen sich dieselben Wetterdaten, und der genaue Standort wird nie gespeichert.
/// </summary>
public sealed record GridCell(double Latitude, double Longitude)
{
    private const double Step = 0.1;

    /// <summary>Stabiler Schluessel fuer Cache und Datenbank, z. B. "51.3_12.4".</summary>
    public string Key => string.Create(CultureInfo.InvariantCulture, $"{Latitude:0.0}_{Longitude:0.0}");

    public static GridCell From(double latitude, double longitude)
    {
        if (latitude is < -90 or > 90 || double.IsNaN(latitude))
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "Breite muss zwischen -90 und 90 liegen.");
        if (longitude is < -180 or > 180 || double.IsNaN(longitude))
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "Laenge muss zwischen -180 und 180 liegen.");

        return new GridCell(Snap(latitude), Snap(longitude));
    }

    // Das zweite Runden entfernt Gleitkomma-Reste wie 51.300000000000004.
    private static double Snap(double value) =>
        Math.Round(Math.Round(value / Step, MidpointRounding.AwayFromZero) * Step, 1);
}
