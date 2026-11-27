using System.Net;
using Rascio.App.Core.Api;
using Rascio.App.Core.Places;
using Rascio.Contracts.Scores;

namespace Rascio.App.Core.Tests;

internal sealed class FakeSettings : IAppSettings
{
    public string ApiBaseUrl { get; set; } = "http://192.168.0.10:8080/";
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
    public Exception? Error { get; set; }
    public (double Lat, double Lon, int Bortle)? LastRequest { get; private set; }

    public Task<NightScoreDto> GetTonightAsync(double lat, double lon, int bortle, CancellationToken ct)
    {
        LastRequest = (lat, lon, bortle);
        if (Error is not null) throw Error;
        return Task.FromResult(Tonight!);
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

internal static class Samples
{
    public static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    private static DateTimeOffset Utc(int d, int h) => new(2026, 12, d, h, 0, 0, TimeSpan.Zero);

    private static readonly FactorsDto Perfect = new(1, 1, 1, 1, 1, 1);

    public static NightScoreDto Night(int score = 57, bool seeing = true) => new(
        Score: score,
        Reason: "Heller Mond: 84 % beleuchtet",
        NightStart: new DateTimeOffset(2026, 12, 9, 14, 55, 0, TimeSpan.Zero),
        NightEnd: new DateTimeOffset(2026, 12, 10, 7, 5, 0, TimeSpan.Zero),
        BestWindowStart: Utc(10, 0),
        BestWindowEnd: Utc(10, 2),
        SummerMode: false,
        SeeingAvailable: seeing,
        Hours:
        [
            new HourScoreDto(Utc(9, 22), 20, "Heller Mond", Perfect),
            new HourScoreDto(Utc(9, 23), 80, "Nahezu perfekte Bedingungen", Perfect),
        ]);

    public static WeekScoreDto Week() => new(
    [
        new NightSummaryDto(Utc(9, 15), Utc(10, 7), 40, "Bewölkt: 60 % Wolken", Utc(9, 20)),
        new NightSummaryDto(Utc(10, 15), Utc(11, 7), 88, "Lichtverschmutzung (Bortle 4)", Utc(10, 23)),
        new NightSummaryDto(Utc(11, 15), Utc(12, 7), 10, "Bewölkt: 95 % Wolken", Utc(11, 21)),
    ]);
}
