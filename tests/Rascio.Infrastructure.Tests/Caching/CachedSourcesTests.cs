using Microsoft.Extensions.Caching.Memory;
using Rascio.Domain.Geo;
using Rascio.Domain.Weather;
using Rascio.Infrastructure.Caching;

namespace Rascio.Infrastructure.Tests.Caching;

public class CachedSourcesTests
{
    private static readonly GridCell Leipzig = GridCell.From(51.3, 12.4);
    private static readonly GridCell Dresden = GridCell.From(51.1, 13.7);
    private static readonly DateTimeOffset T = new(2026, 12, 9, 21, 0, 0, TimeSpan.Zero);

    private sealed class CountingWeather(Func<IReadOnlyList<WeatherHour>> result) : IWeatherSource
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<WeatherHour>> GetHourlyAsync(GridCell cell, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(result());
        }
    }

    private sealed class CountingSeeing(IReadOnlyList<SeeingPoint> result) : ISeeingSource
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<SeeingPoint>> GetForecastAsync(GridCell cell, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private static MemoryCache NewCache() => new(new MemoryCacheOptions());

    [Fact]
    public async Task Weather_is_fetched_once_per_cell()
    {
        var inner = new CountingWeather(() => [new WeatherHour(T, 0, 0, 0, 50, 5)]);
        var cached = new CachedWeatherSource(inner, NewCache());

        await cached.GetHourlyAsync(Leipzig, CancellationToken.None);
        await cached.GetHourlyAsync(Leipzig, CancellationToken.None);
        await cached.GetHourlyAsync(Dresden, CancellationToken.None);

        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task Weather_errors_are_not_cached()
    {
        var fail = true;
        var inner = new CountingWeather(() => fail ? throw new HttpRequestException("down") : []);
        var cached = new CachedWeatherSource(inner, NewCache());

        await Assert.ThrowsAsync<HttpRequestException>(() => cached.GetHourlyAsync(Leipzig, CancellationToken.None));
        fail = false;
        await cached.GetHourlyAsync(Leipzig, CancellationToken.None);

        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task Seeing_results_are_cached()
    {
        var inner = new CountingSeeing([new SeeingPoint(T, 3, 3)]);
        var cached = new CachedSeeingSource(inner, NewCache());

        await cached.GetForecastAsync(Leipzig, CancellationToken.None);
        await cached.GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task Empty_seeing_fallback_is_not_cached_so_the_next_request_retries()
    {
        var inner = new CountingSeeing([]);
        var cached = new CachedSeeingSource(inner, NewCache());

        await cached.GetForecastAsync(Leipzig, CancellationToken.None);
        await cached.GetForecastAsync(Leipzig, CancellationToken.None);

        Assert.Equal(2, inner.Calls);
    }
}
