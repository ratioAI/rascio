using Microsoft.Extensions.Caching.Memory;
using Rascio.Domain.Geo;
using Rascio.Domain.Weather;

namespace Rascio.Infrastructure.Caching;

/// <summary>
/// Cache pro Rasterzelle vor Open-Meteo. Alle Nutzer einer Zelle teilen sich eine Abfrage pro Stunde.
/// Fehler werden nicht gecacht.
/// </summary>
public sealed class CachedWeatherSource(IWeatherSource inner, IMemoryCache cache) : IWeatherSource
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<WeatherHour>> GetHourlyAsync(GridCell cell, CancellationToken ct)
    {
        var key = $"weather:{cell.Key}";
        if (cache.TryGetValue(key, out IReadOnlyList<WeatherHour>? cached) && cached is not null)
            return cached;

        var fresh = await inner.GetHourlyAsync(cell, ct);
        cache.Set(key, fresh, CacheEntry.For(Lifetime));
        return fresh;
    }
}

/// <summary>
/// Cache pro Rasterzelle vor 7Timer. Das Modell rechnet nur alle paar Stunden neu, daher 3 Stunden Lebensdauer.
/// Eine leere Liste (Ausfall-Fallback) wird nicht gecacht, damit die naechste Anfrage es erneut versucht.
/// </summary>
public sealed class CachedSeeingSource(ISeeingSource inner, IMemoryCache cache) : ISeeingSource
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(3);

    public async Task<IReadOnlyList<SeeingPoint>> GetForecastAsync(GridCell cell, CancellationToken ct)
    {
        var key = $"seeing:{cell.Key}";
        if (cache.TryGetValue(key, out IReadOnlyList<SeeingPoint>? cached) && cached is not null)
            return cached;

        var fresh = await inner.GetForecastAsync(cell, ct);
        if (fresh.Count > 0)
            cache.Set(key, fresh, CacheEntry.For(Lifetime));
        return fresh;
    }
}

/// <summary>Einträge zählen je 1 gegen die Obergrenze des Caches (siehe InfrastructureSetup.MaxCacheEntries).</summary>
internal static class CacheEntry
{
    public static MemoryCacheEntryOptions For(TimeSpan lifetime) =>
        new() { AbsoluteExpirationRelativeToNow = lifetime, Size = 1 };
}
