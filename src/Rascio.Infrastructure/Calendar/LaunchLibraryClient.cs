using System.Text.Json;
using Polly.Timeout;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Rascio.Domain.Calendar;
using Rascio.Infrastructure.Caching;

namespace Rascio.Infrastructure.Calendar;

/// <summary>
/// Raketenstarts von Launch Library 2 (The Space Devs). Ohne API-Key sind nur 15 Anfragen pro Stunde erlaubt,
/// deshalb steht immer ein Cache davor. Fehler fuehren zu "nicht verfuegbar", nie zu einem Absturz.
/// </summary>
public sealed class LaunchLibraryClient(HttpClient http, ILogger<LaunchLibraryClient> logger) : ILaunchSource
{
    public async Task<LaunchFeed> GetUpcomingAsync(CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync("launches/upcoming/?limit=30", ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync(ct);
            using var json = JsonDocument.Parse(body);
            return new LaunchFeed(Parse(json.RootElement), Available: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or JsonException or FormatException or KeyNotFoundException
                                   || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "Launch Library nicht erreichbar, Kalender ohne Raketenstarts");
            return LaunchFeed.Unavailable;
        }
    }

    private static List<SkyEvent> Parse(JsonElement root)
    {
        var result = new List<SkyEvent>();
        foreach (var launch in root.GetProperty("results").EnumerateArray())
        {
            var id = Text(launch, "id");
            var name = Text(launch, "name");
            var net = Text(launch, "net");
            if (id is null || name is null || net is null || !DateTimeOffset.TryParse(net, out var start))
                continue;

            // Status zuerst: lange Startplatznamen werden in der App abgeschnitten
            var parts = new[]
            {
                Text(launch, "status", "abbrev") is { } status ? $"Status: {status}" : null,
                Text(launch, "launch_service_provider", "name"),
                Text(launch, "pad", "location", "name"),
            }.Where(p => p is not null).ToList();

            var description = parts.Count > 0 ? string.Join(" · ", parts) : "Startzeit kann sich noch verschieben.";
            result.Add(new SkyEvent($"launch-{id}", SkyEventType.RocketLaunch, name, description, start.ToUniversalTime()));
        }

        return result;
    }

    // Liest einen verschachtelten Text-Wert; null, wenn ein Teil fehlt oder null ist.
    private static string? Text(JsonElement element, params string[] path)
    {
        foreach (var name in path)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out element))
                return null;
        }

        return element.ValueKind == JsonValueKind.String ? element.GetString() : null;
    }
}

/// <summary>Cache fuer 30 Minuten (2 Anfragen pro Stunde). Ein Ausfall wird nicht gecacht.</summary>
public sealed class CachedLaunchSource(ILaunchSource inner, IMemoryCache cache) : ILaunchSource
{
    private const string Key = "launches:upcoming";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public async Task<LaunchFeed> GetUpcomingAsync(CancellationToken ct)
    {
        if (cache.TryGetValue(Key, out LaunchFeed? cached) && cached is not null)
            return cached;

        var fresh = await inner.GetUpcomingAsync(ct);
        if (fresh.Available)
            cache.Set(Key, fresh, CacheEntry.For(Lifetime));
        return fresh;
    }
}
