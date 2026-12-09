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

        Assert.Equal(4, vm.Hours.Count);
        Assert.Equal("23:00", vm.Hours[0].TimeText);
        Assert.Equal(20, vm.Hours[0].Score);
        Assert.Equal(ScoreRating.Poor, vm.Hours[0].Rating);
        Assert.Equal(ScoreRating.Excellent, vm.Hours[1].Rating);
    }

    [Fact]
    public async Task Hours_in_the_best_window_are_highlighted()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night() });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal([false, false, true, true], vm.Hours.Select(h => h.Highlight));
    }

    [Fact]
    public async Task Refresh_lists_the_six_factors_of_the_best_window()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night(57) });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("Warum 57?", vm.FactorsTitle);
        Assert.True(vm.HasFactors);
        Assert.Equal(["Dunkelheit", "Wolkenfrei", "Mondfrei", "Dunkler Ort", "Ruhige Luft", "Komfort"],
            vm.Factors.Select(f => f.Label));
        Assert.Equal([100, 100, 80, 80, 50, 95], vm.Factors.Select(f => f.Value));
        Assert.Equal(0.95, vm.Factors[5].Progress, precision: 3);
    }

    [Fact]
    public async Task Factors_stay_empty_without_hours_in_the_best_window()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night(windowHours: false) });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.True(vm.HasData);
        Assert.Empty(vm.Factors);
        Assert.False(vm.HasFactors);
    }

    [Fact]
    public async Task Reason_caption_names_the_biggest_loss()
    {
        var vm = ViewModel(new FakeApi { Tonight = Samples.Night() });
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.Equal("Größter Abzug", vm.ReasonCaption);

        var perfect = ViewModel(new FakeApi { Tonight = Samples.Night(98, reason: "Nahezu perfekte Bedingungen") });
        await perfect.RefreshCommand.ExecuteAsync(null);
        Assert.Null(perfect.ReasonCaption);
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
