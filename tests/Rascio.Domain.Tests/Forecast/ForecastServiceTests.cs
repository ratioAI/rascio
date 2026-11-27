using Rascio.Domain.Forecast;
using Rascio.Domain.Geo;
using Rascio.Domain.Scoring;
using Rascio.Domain.Sky;
using Rascio.Domain.Weather;

namespace Rascio.Domain.Tests.Forecast;

public class ForecastServiceTests
{
    private static readonly GridCell Cell = GridCell.From(51.3, 12.4);
    private static readonly DateTimeOffset Noon = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Jede Nacht geht von 20:30 bis 06:30 UTC; die Sonne steht immer tief, der Mond ist unsichtbar.</summary>
    private sealed class FakeSky : ISkyCalculator
    {
        public double SunAltitude(GridCell place, DateTimeOffset time) => -30;
        public double MoonAltitude(GridCell place, DateTimeOffset time) => -10;
        public double MoonIllumination(DateTimeOffset time) => 0;

        public NightWindow NextNight(GridCell place, DateTimeOffset from)
        {
            var start = new DateTimeOffset(from.Year, from.Month, from.Day, 20, 30, 0, TimeSpan.Zero);
            if (start <= from) start = start.AddDays(1);
            return new NightWindow(start, start.AddHours(10));
        }
    }

    private sealed class FakeWeather(IReadOnlyList<WeatherHour> hours) : IWeatherSource
    {
        public Task<IReadOnlyList<WeatherHour>> GetHourlyAsync(GridCell cell, CancellationToken ct) => Task.FromResult(hours);
    }

    private sealed class FakeSeeing(IReadOnlyList<SeeingPoint> points) : ISeeingSource
    {
        public Task<IReadOnlyList<SeeingPoint>> GetForecastAsync(GridCell cell, CancellationToken ct) => Task.FromResult(points);
    }

    private static List<WeatherHour> ClearHours(DateTimeOffset from, int count) =>
        Enumerable.Range(0, count).Select(i => new WeatherHour(from.AddHours(i), 0, 0, 0, 60, 5)).ToList();

    private static ForecastService Service(IReadOnlyList<WeatherHour> weather, IReadOnlyList<SeeingPoint>? seeing = null) =>
        new(new FakeWeather(weather), new FakeSeeing(seeing ?? []), new FakeSky(),
            new NightScorer(new ScoreCalculator(ScoreWeights.Default)));

    [Fact]
    public async Task Tonight_scores_every_full_hour_inside_the_night()
    {
        var service = Service(ClearHours(Noon, 48));

        var night = await service.TonightAsync(Cell, bortle: 1, now: Noon, CancellationToken.None);

        Assert.NotNull(night);
        // 21:00 bis 06:00 = 10 volle Stunden innerhalb von 20:30 bis 06:30
        Assert.Equal(10, night.Score.Hours.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 21, 0, 0, TimeSpan.Zero), night.Score.Hours[0].Time);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 20, 30, 0, TimeSpan.Zero), night.Window.Start);
    }

    [Fact]
    public async Task Hours_without_weather_are_skipped()
    {
        var weather = ClearHours(new DateTimeOffset(2026, 12, 9, 21, 0, 0, TimeSpan.Zero), 3);

        var night = await Service(weather).TonightAsync(Cell, 1, Noon, CancellationToken.None);

        Assert.NotNull(night);
        Assert.Equal(3, night.Score.Hours.Count);
    }

    [Fact]
    public async Task Night_without_any_weather_returns_null()
    {
        var night = await Service([]).TonightAsync(Cell, 1, Noon, CancellationToken.None);

        Assert.Null(night);
    }

    [Fact]
    public async Task Seeing_is_taken_from_the_nearest_point_within_90_minutes()
    {
        var seeing = new List<SeeingPoint> { new(new DateTimeOffset(2026, 12, 9, 21, 0, 0, TimeSpan.Zero), 1, 1) };

        var night = await Service(ClearHours(Noon, 48), seeing).TonightAsync(Cell, 1, Noon, CancellationToken.None);

        Assert.NotNull(night);
        Assert.Equal(1.0, night.Score.Hours[1].Factors.Atmosphere, 6); // 22:00, 60 Minuten entfernt
        Assert.Equal(0.5, night.Score.Hours[2].Factors.Atmosphere, 6); // 23:00, 120 Minuten entfernt: neutral
        Assert.True(night.SeeingAvailable);
    }

    [Fact]
    public async Task Missing_seeing_source_is_reported()
    {
        var night = await Service(ClearHours(Noon, 48)).TonightAsync(Cell, 1, Noon, CancellationToken.None);

        Assert.NotNull(night);
        Assert.False(night.SeeingAvailable);
    }

    [Fact]
    public async Task Week_returns_consecutive_nights_while_weather_lasts()
    {
        // Wetter bis 12.12. 23:00: Naechte 9./10., 10./11., 11./12. und der Anfang der 12./13.
        var service = Service(ClearHours(Noon, 84));

        var week = await service.WeekAsync(Cell, 1, Noon, CancellationToken.None);

        Assert.Equal(4, week.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 20, 30, 0, TimeSpan.Zero), week[1].Window.Start);
    }

    [Fact]
    public async Task Week_never_returns_more_than_seven_nights()
    {
        var week = await Service(ClearHours(Noon, 24 * 10)).WeekAsync(Cell, 1, Noon, CancellationToken.None);

        Assert.Equal(7, week.Count);
    }
}
