using System.Globalization;
using System.Text.Json;
using Polly.Timeout;
using Microsoft.Extensions.Logging;
using Rascio.Domain.Geo;
using Rascio.Domain.Weather;

namespace Rascio.Infrastructure.Weather;

/// <summary>
/// Seeing und Transparenz aus dem ASTRO-Produkt von 7Timer (3-Stunden-Raster, 72 Stunden).
/// Optionale Quelle: bei jedem Fehler gibt es eine leere Liste, der Score rechnet dann neutral weiter.
/// </summary>
public sealed class SevenTimerClient(HttpClient http, ILogger<SevenTimerClient> logger) : ISeeingSource
{
    public async Task<IReadOnlyList<SeeingPoint>> GetForecastAsync(GridCell cell, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"bin/astro.php?lon={cell.Longitude:0.0}&lat={cell.Latitude:0.0}&ac=0&unit=metric&output=json&tzshift=0");

        try
        {
            using var response = await http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync(ct);
            using var json = JsonDocument.Parse(body);
            return Parse(json.RootElement);
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or JsonException or FormatException or KeyNotFoundException
                                   || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "7Timer nicht erreichbar fuer Zelle {Cell}, Score rechnet ohne Seeing", cell.Key);
            return [];
        }
    }

    private static List<SeeingPoint> Parse(JsonElement root)
    {
        var init = DateTimeOffset.ParseExact(root.GetProperty("init").GetString()!, "yyyyMMddHH",
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

        return root.GetProperty("dataseries").EnumerateArray()
            .Select(p => new SeeingPoint(
                init.AddHours(p.GetProperty("timepoint").GetInt32()),
                ValidScale(p, "seeing"),
                ValidScale(p, "transparency")))
            .ToList();
    }

    // 7Timer markiert fehlende Werte mit -9999; gueltig ist nur 1 bis 8.
    private static int? ValidScale(JsonElement point, string name) =>
        point.TryGetProperty(name, out var v) && v.TryGetInt32(out var value) && value is >= 1 and <= 8
            ? value
            : null;
}
