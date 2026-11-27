using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;
using Rascio.App.Core.ViewModels;

namespace Rascio.App.Core.Tests;

public class WeekViewModelTests
{
    private static WeekViewModel ViewModel(FakeApi api) =>
        new(api, new LocationResolver(new FakeSettings(), new FakePlaces(), new FakeLocation((51.34, 12.37))),
            Samples.Berlin);

    [Fact]
    public async Task Refresh_lists_every_night_with_day_and_rating()
    {
        var vm = ViewModel(new FakeApi { Week = Samples.Week() });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(3, vm.Nights.Count);
        Assert.EndsWith("09.12.", vm.Nights[0].DayText);
        Assert.Equal(ScoreRating.Moderate, vm.Nights[0].Rating);
        Assert.Equal("ab 21:00 Uhr", vm.Nights[0].BestTimeText);
    }

    [Fact]
    public async Task Best_night_of_the_week_is_highlighted()
    {
        var vm = ViewModel(new FakeApi { Week = Samples.Week() });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.False(vm.Nights[0].IsBest);
        Assert.True(vm.Nights[1].IsBest);
        Assert.False(vm.Nights[2].IsBest);
    }

    [Fact]
    public async Task Error_is_shown()
    {
        var vm = ViewModel(new FakeApi { Error = new ApiException("kaputt") });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("kaputt", vm.ErrorMessage);
        Assert.Empty(vm.Nights);
    }
}
