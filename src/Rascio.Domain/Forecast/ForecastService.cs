using Rascio.Domain.Geo;
using Rascio.Domain.Scoring;
using Rascio.Domain.Sky;
using Rascio.Domain.Weather;

namespace Rascio.Domain.Forecast;

/// <summary>Vorhersage einer Nacht. SeeingAvailable ist false, wenn 7Timer keine Daten geliefert hat.</summary>
public sealed record NightForecast(NightWindow Window, NightScore Score, bool SeeingAvailable);

/// <summary>
/// Fuehrt Wetter, Seeing und Himmelsberechnung zu Nacht-Scores zusammen.
/// Kennt nur Schnittstellen; woher die Daten kommen und ob sie gecacht sind, entscheidet die Infrastruktur.
/// </summary>
public sealed class ForecastService(IWeatherSource weather, ISeeingSource seeing, ISkyCalculator sky, NightScorer scorer)
{
    public const int MaxNights = 7;
    private static readonly TimeSpan SeeingTolerance = TimeSpan.FromMinutes(90);

    public async Task<NightForecast?> TonightAsync(GridCell cell, int bortle, DateTimeOffset now, CancellationToken ct)
    {
        var nights = await ForecastNightsAsync(cell, bortle, now, maxNights: 1, ct);
        return nights.Count > 0 ? nights[0] : null;
    }

    public Task<IReadOnlyList<NightForecast>> WeekAsync(GridCell cell, int bortle, DateTimeOffset now, CancellationToken ct) =>
        ForecastNightsAsync(cell, bortle, now, MaxNights, ct);

    private async Task<IReadOnlyList<NightForecast>> ForecastNightsAsync(
        GridCell cell, int bortle, DateTimeOffset now, int maxNights, CancellationToken ct)
    {
        // Beide Quellen parallel abfragen.
        var weatherTask = weather.GetHourlyAsync(cell, ct);
        var seeingTask = seeing.GetForecastAsync(cell, ct);
        await Task.WhenAll(weatherTask, seeingTask);

        var weatherByHour = weatherTask.Result.ToDictionary(h => h.Time.ToUniversalTime());
        var seeingPoints = seeingTask.Result;

        var result = new List<NightForecast>();
        var from = now;

        while (result.Count < maxNights)
        {
            var window = sky.NextNight(cell, from);
            if (window is null) break;

            var night = BuildNight(cell, bortle, window, weatherByHour, seeingPoints);
            if (night is null) break; // Ende der Wettervorhersage erreicht

            result.Add(night);
            from = window.End;
        }

        return result;
    }

    private NightForecast? BuildNight(
        GridCell cell, int bortle, NightWindow window,
        IReadOnlyDictionary<DateTimeOffset, WeatherHour> weatherByHour, IReadOnlyList<SeeingPoint> seeingPoints)
    {
        var hours = new List<HourConditions>();
        var seeingFound = false;

        for (var t = CeilToHour(window.Start); t < window.End; t = t.AddHours(1))
        {
            if (!weatherByHour.TryGetValue(t, out var w)) continue;

            var s = NearestSeeing(seeingPoints, t);
            seeingFound |= s is not null;

            hours.Add(new HourConditions(
                t,
                SunAltitude: sky.SunAltitude(cell, t),
                MoonAltitude: sky.MoonAltitude(cell, t),
                MoonIllumination: sky.MoonIllumination(t),
                w.CloudLow, w.CloudMid, w.CloudHigh, w.Humidity, w.WindKmh,
                s?.Seeing, s?.Transparency));
        }

        return hours.Count == 0
            ? null
            : new NightForecast(window, scorer.ScoreNight(hours, bortle), seeingFound);
    }

    private static SeeingPoint? NearestSeeing(IReadOnlyList<SeeingPoint> points, DateTimeOffset time) =>
        points
            .Where(p => (p.Time - time).Duration() <= SeeingTolerance)
            .MinBy(p => (p.Time - time).Duration());

    private static DateTimeOffset CeilToHour(DateTimeOffset time)
    {
        var utc = time.ToUniversalTime();
        var floor = new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, TimeSpan.Zero);
        return floor == utc ? floor : floor.AddHours(1);
    }
}
