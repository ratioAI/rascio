using System.Net;
using Rascio.App.Core.Api;
using Rascio.App.Core.Places;
using Rascio.Contracts.Calendar;
using Rascio.Contracts.Scores;

namespace Rascio.App.Core.Tests;

internal sealed class FakeSettings : IAppSettings
{
    public const string StandardApiBaseUrl = "https://rascio.example.de";

    private string _apiBaseUrl = "http://192.168.0.10:8080/";

    public string ApiBaseUrl
    {
        get => _apiBaseUrl.Length == 0 ? StandardApiBaseUrl : _apiBaseUrl;
        set
        {
            _apiBaseUrl = value;
            ApiBaseUrlWrites++;
        }
    }

    public int ApiBaseUrlWrites { get; private set; }
    public Guid? SelectedPlaceId { get; set; }
    public int CurrentLocationBortle { get; set; } = 4;
}

internal sealed class FakePlaces : IPlaceRepository
{
    private readonly List<Place> _places = [];

    public IReadOnlyList<Place> GetAll() => _places.ToList();

    public void Upsert(Place place)
    {
        _places.RemoveAll(p => p.Id == place.Id);
        _places.Add(place);
    }

    public void Delete(Guid id) => _places.RemoveAll(p => p.Id == id);
}

internal sealed class FakeLocation((double Latitude, double Longitude)? position) : ILocationService
{
    public (double Latitude, double Longitude)? Position { get; set; } = position;

    public Task<(double Latitude, double Longitude)?> GetCurrentAsync(CancellationToken ct) => Task.FromResult(Position);
}

internal sealed class FakeApi : IRascioApi
{
    public NightScoreDto? Tonight { get; set; }
    public WeekScoreDto? Week { get; set; }
    public CalendarDto? Calendar { get; set; }
    public int CalendarCalls { get; private set; }
    public (DateTimeOffset From, DateTimeOffset To)? LastCalendarRange { get; private set; }
    public Exception? Error { get; set; }
    public (double Lat, double Lon, int Bortle)? LastRequest { get; private set; }

    public Task<NightScoreDto> GetTonightAsync(double lat, double lon, int bortle, CancellationToken ct)
    {
        LastRequest = (lat, lon, bortle);
        if (Error is not null) throw Error;
        return Task.FromResult(Tonight!);
    }

    public Task<CalendarDto> GetEventsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        CalendarCalls++;
        LastCalendarRange = (from, to);
        if (Error is not null) throw Error;
        return Task.FromResult(Calendar!);
    }

    public Task<WeekScoreDto> GetWeekAsync(double lat, double lon, int bortle, CancellationToken ct)
    {
        LastRequest = (lat, lon, bortle);
        if (Error is not null) throw Error;
        return Task.FromResult(Week!);
    }
}

internal sealed class FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<Uri> Requests { get; } = [];

    public static FakeHttpHandler Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_ => new HttpResponseMessage(status) { Content = new StringContent(body) });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(respond(request));
    }
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal static class Samples
{
    public static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    private static DateTimeOffset Utc(int d, int h) => new(2026, 12, d, h, 0, 0, TimeSpan.Zero);

    private static readonly FactorsDto Perfect = new(1, 1, 1, 1, 1, 1);

    public static NightScoreDto Night(int score = 57, bool seeing = true,
        string reason = "Heller Mond: 84 % beleuchtet", bool windowHours = true)
    {
        List<HourScoreDto> hours =
        [
            new HourScoreDto(Utc(9, 22), 20, "Heller Mond", Perfect),
            new HourScoreDto(Utc(9, 23), 80, "Nahezu perfekte Bedingungen", Perfect),
        ];
        if (windowHours)
        {
            // Die beiden Stunden des besten Fensters 01:00–03:00 Uhr Ortszeit.
            hours.Add(new HourScoreDto(Utc(10, 0), 58, "Heller Mond", new FactorsDto(1, 1, 0.9, 0.8, 0.5, 1)));
            hours.Add(new HourScoreDto(Utc(10, 1), 56, "Heller Mond", new FactorsDto(1, 1, 0.7, 0.8, 0.5, 0.9)));
        }

        return new(
            Score: score,
            Reason: reason,
            NightStart: new DateTimeOffset(2026, 12, 9, 14, 55, 0, TimeSpan.Zero),
            NightEnd: new DateTimeOffset(2026, 12, 10, 7, 5, 0, TimeSpan.Zero),
            BestWindowStart: Utc(10, 0),
            BestWindowEnd: Utc(10, 2),
            SummerMode: false,
            SeeingAvailable: seeing,
            Hours: hours);
    }

    public static WeekScoreDto Week() => new(
    [
        new NightSummaryDto(Utc(9, 15), Utc(10, 7), 40, "Bewölkt: 60 % Wolken", Utc(9, 20), HourScores: [10, 80]),
        new NightSummaryDto(Utc(10, 15), Utc(11, 7), 88, "Lichtverschmutzung (Bortle 4)", Utc(10, 23)),
        new NightSummaryDto(Utc(11, 15), Utc(12, 7), 10, "Bewölkt: 95 % Wolken", Utc(11, 21)),
    ]);

    public static CalendarDto Calendar(bool launches = true) => new(
    [
        new SkyEventDto("launch-1", "RocketLaunch", "Falcon 9 | Starlink", "SpaceX · Status: Go",
            new DateTimeOffset(2026, 12, 10, 14, 30, 0, TimeSpan.Zero), null, null),
        new SkyEventDto("meteor-geminiden-2026", "MeteorShower", "Geminiden", "Bis zu 150 Meteore pro Stunde.",
            new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero), null, null),
        new SkyEventDto("moon-full-2026-12-24", "FullMoon", "Vollmond", "Heller Mond.",
            new DateTimeOffset(2026, 12, 24, 1, 28, 0, TimeSpan.Zero), null, null),
        new SkyEventDto("eclipse-solar-2027-02-06", "SolarEclipse", "Ringförmige Sonnenfinsternis", "Zentral bei 31° S.",
            new DateTimeOffset(2027, 2, 6, 15, 59, 0, TimeSpan.Zero), null, null),
    ], launches);
}
