using System.Globalization;
using System.Text.Json;
using Polly;
using Rascio.Domain.Geo;
using Rascio.Domain.Weather;

namespace Rascio.Infrastructure.Weather;

/// <summary>
/// Stuendliche Wolken, Luftfeuchte und Wind von Open-Meteo (kostenlos, ohne API-Key).
/// Pflichtquelle: Fehler werden weitergereicht, damit die API sauber 503 meldet.
/// </summary>
public sealed class OpenMeteoClient(HttpClient http) : IWeatherSource
{
    private const string HourlyFields =
        "cloud_cover_low,cloud_cover_mid,cloud_cover_high,relative_humidity_2m,wind_speed_10m";

    public async Task<IReadOnlyList<WeatherHour>> GetHourlyAsync(GridCell cell, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"v1/forecast?latitude={cell.Latitude:0.0}&longitude={cell.Longitude:0.0}&hourly={HourlyFields}&timezone=UTC&forecast_days=8");

        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync(url, ct);
        }
        catch (ExecutionRejectedException ex)
        {
            // Polly hat abgelehnt: Zeitlimit nach allen Versuchen oder offener Circuit Breaker.
            // Fuer den Rest der App ist beides ein normaler Ausfall.
            throw new HttpRequestException("Open-Meteo ist gerade nicht erreichbar.", ex);
        }

        using var _ = response;
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return Parse(json.RootElement.GetProperty("hourly"));
    }

    private static List<WeatherHour> Parse(JsonElement hourly)
    {
        var times = hourly.GetProperty("time");
        var low = hourly.GetProperty("cloud_cover_low");
        var mid = hourly.GetProperty("cloud_cover_mid");
        var high = hourly.GetProperty("cloud_cover_high");
        var humidity = hourly.GetProperty("relative_humidity_2m");
        var wind = hourly.GetProperty("wind_speed_10m");

        var result = new List<WeatherHour>(times.GetArrayLength());
        for (var i = 0; i < times.GetArrayLength(); i++)
        {
            // Open-Meteo liefert null, wenn ein Modell fuer eine Stunde keinen Wert hat.
            if (!TryGet(low, i, out var l) || !TryGet(mid, i, out var m) || !TryGet(high, i, out var h)
                || !TryGet(humidity, i, out var rh) || !TryGet(wind, i, out var w))
                continue;

            var time = DateTimeOffset.ParseExact(times[i].GetString()!, "yyyy-MM-dd'T'HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

            result.Add(new WeatherHour(time, l, m, h, rh, w));
        }

        return result;
    }

    private static bool TryGet(JsonElement array, int index, out double value)
    {
        value = 0;
        if (index >= array.GetArrayLength()) return false;
        var item = array[index];
        if (item.ValueKind != JsonValueKind.Number) return false;
        value = item.GetDouble();
        return true;
    }
}
