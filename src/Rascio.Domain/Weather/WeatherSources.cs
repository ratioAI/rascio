using Rascio.Domain.Geo;

namespace Rascio.Domain.Weather;

/// <summary>Wetterwerte einer Stunde. Wolken und Luftfeuchte in Prozent, Wind in km/h.</summary>
public sealed record WeatherHour(
    DateTimeOffset Time, double CloudLow, double CloudMid, double CloudHigh, double Humidity, double WindKmh);

/// <summary>Seeing und Transparenz (7Timer-Skala 1 bester bis 8 schlechtester Wert), null wenn unbekannt.</summary>
public sealed record SeeingPoint(DateTimeOffset Time, int? Seeing, int? Transparency);

/// <summary>Pflichtquelle: ohne Wetter gibt es keinen Score.</summary>
public interface IWeatherSource
{
    Task<IReadOnlyList<WeatherHour>> GetHourlyAsync(GridCell cell, CancellationToken ct);
}

/// <summary>Optionale Quelle: faellt sie aus, liefert sie eine leere Liste und der Score rechnet neutral weiter.</summary>
public interface ISeeingSource
{
    Task<IReadOnlyList<SeeingPoint>> GetForecastAsync(GridCell cell, CancellationToken ct);
}
