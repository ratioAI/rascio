using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;
using Rascio.App.Core.ViewModels;

namespace Rascio.App.Core.Tests;

public class TonightViewModelTests
{
    private static TonightViewModel ViewModel(FakeApi api, FakeLocation? gps = null) =>
        new(api, new LocationResolver(new FakeSettings(), new FakePlaces(), gps ?? new FakeLocation((51.34, 12.37))),
            Samples.Berlin);

    [Fact]
    public async Task Refresh_shows_score_rating_and_reason()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night(57) });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.True(vm.HasData);
        Assert.Equal(57, vm.Score);
        Assert.Equal(ScoreRating.Good, vm.Rating);
        Assert.Equal("Gut", vm.RatingLabel);
        Assert.Equal("Heller Mond: 84 % beleuchtet", vm.Reason);
        Assert.Equal(LocationResolver.CurrentLocationName, vm.PlaceName);
        Assert.Null(vm.ErrorMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Refresh_shows_best_window_and_night_in_local_time()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night() });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("01:00–03:00 Uhr", vm.BestWindowText);
        Assert.Equal("Dunkel von 15:55 bis 08:05 Uhr", vm.NightText);
    }

    [Fact]
    public async Task Refresh_fills_the_hourly_bars()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night() });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Hours.Count);
        Assert.Equal("23:00", vm.Hours[0].TimeText);
        Assert.Equal(ScoreRating.Poor, vm.Hours[0].Rating);
        Assert.Equal(ScoreRating.Excellent, vm.Hours[1].Rating);
        Assert.True(vm.Hours[1].BarHeight > vm.Hours[0].BarHeight);
    }

    [Fact]
    public async Task Missing_seeing_is_mentioned()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night(seeing: false) });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("Ohne Seeing-Daten berechnet", vm.SeeingHint);
    }

    [Fact]
    public async Task Api_error_is_shown_instead_of_data()
    {
        var vm = ViewModel(new FakeApi { Error = new ApiException("Server nicht erreichbar.") });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.False(vm.HasData);
        Assert.Equal("Server nicht erreichbar.", vm.ErrorMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Missing_location_is_explained()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night() }, new FakeLocation(null));

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("Standort nicht verfügbar. Erlaube den Standortzugriff oder wähle unter „Orte“ einen gespeicherten Ort.",
            vm.ErrorMessage);
    }

    [Fact]
    public async Task Successful_refresh_clears_an_old_error()
    {
        var api = new FakeApi { Error = new ApiException("weg") };
        var vm = ViewModel(api);
        await vm.RefreshCommand.ExecuteAsync(null);

        api.Error = null;
        api.Tonight = Samples.Night();
        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Null(vm.ErrorMessage);
        Assert.True(vm.HasData);
    }
}
