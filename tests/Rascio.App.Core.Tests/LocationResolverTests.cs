using Rascio.App.Core.Places;

namespace Rascio.App.Core.Tests;

public class LocationResolverTests
{
    private static readonly Place DarkSpot = new(Guid.NewGuid(), "Dahlener Heide", 51.36, 12.97, 3);

    [Fact]
    public async Task Selected_place_wins_over_gps()
    {
        var places = new FakePlaces();
        places.Upsert(DarkSpot);
        var settings = new FakeSettings { SelectedPlaceId = DarkSpot.Id };
        var resolver = new LocationResolver(settings, places, new FakeLocation((51.34, 12.37)));

        var location = await resolver.ResolveAsync(CancellationToken.None);

        Assert.Equal("Dahlener Heide", location.Name);
        Assert.Equal(51.36, location.Latitude, 6);
        Assert.Equal(3, location.Bortle);
    }

    [Fact]
    public async Task Without_selection_gps_is_used_with_default_bortle()
    {
        var settings = new FakeSettings { CurrentLocationBortle = 6 };
        var resolver = new LocationResolver(settings, new FakePlaces(), new FakeLocation((51.34, 12.37)));

        var location = await resolver.ResolveAsync(CancellationToken.None);

        Assert.Equal(LocationResolver.CurrentLocationName, location.Name);
        Assert.Equal(12.37, location.Longitude, 6);
        Assert.Equal(6, location.Bortle);
    }

    [Fact]
    public async Task Deleted_selection_falls_back_to_gps()
    {
        var settings = new FakeSettings { SelectedPlaceId = Guid.NewGuid() };
        var resolver = new LocationResolver(settings, new FakePlaces(), new FakeLocation((51.34, 12.37)));

        var location = await resolver.ResolveAsync(CancellationToken.None);

        Assert.Equal(LocationResolver.CurrentLocationName, location.Name);
    }

    [Fact]
    public async Task Missing_gps_is_reported()
    {
        var resolver = new LocationResolver(new FakeSettings(), new FakePlaces(), new FakeLocation(null));

        await Assert.ThrowsAsync<LocationUnavailableException>(() => resolver.ResolveAsync(CancellationToken.None));
    }
}
