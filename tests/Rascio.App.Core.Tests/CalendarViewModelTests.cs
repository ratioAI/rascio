using Rascio.App.Core.Api;
using Rascio.App.Core.ViewModels;

namespace Rascio.App.Core.Tests;

public class CalendarViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private static CalendarViewModel ViewModel(FakeApi api) => new(api, Samples.Berlin, new FixedClock(Now));

    [Fact]
    public async Task Refresh_loads_the_next_90_days()
    {
        var api = new FakeApi { Calendar = Samples.Calendar() };
        var vm = ViewModel(api);

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal((Now, Now.AddDays(90)), api.LastCalendarRange);
        Assert.Equal(4, vm.Events.Count);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task Events_show_local_day_time_and_type()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });

        await vm.RefreshCommand.ExecuteAsync(null);

        var fullMoon = vm.Events[2];
        Assert.Equal("Vollmond", fullMoon.Title);
        Assert.Equal("Vollmond", fullMoon.TypeLabel);
        Assert.EndsWith("24.12.", fullMoon.DayText);
        Assert.Equal("02:28 Uhr", fullMoon.TimeText);
        Assert.Equal("Raketenstart", vm.Events[0].TypeLabel);
    }

    [Fact]
    public async Task Meteor_showers_are_shown_as_a_night_without_time()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });

        await vm.RefreshCommand.ExecuteAsync(null);

        var geminids = vm.Events[1];
        Assert.Equal("Nacht zum 14.12.", geminids.DayText);
        Assert.Equal("", geminids.TimeText);
        Assert.Equal("Meteore", geminids.TypeLabel);
    }

    [Fact]
    public async Task Filter_narrows_the_list_without_reloading()
    {
        var api = new FakeApi { Calendar = Samples.Calendar() };
        var vm = ViewModel(api);
        await vm.RefreshCommand.ExecuteAsync(null);

        vm.SelectedFilter = vm.Filters.Single(f => f.Label == "Finsternisse");
        Assert.Equal("Ringförmige Sonnenfinsternis", Assert.Single(vm.Events).Title);

        vm.SelectedFilter = vm.Filters[0];
        Assert.Equal(4, vm.Events.Count);
        Assert.Equal(1, api.CalendarCalls);
    }

    [Fact]
    public async Task Empty_filter_result_is_explained()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });
        await vm.RefreshCommand.ExecuteAsync(null);

        vm.SelectedFilter = vm.Filters.Single(f => f.Label == "Planeten");

        Assert.Empty(vm.Events);
        Assert.Equal("Keine Ereignisse dieser Art in den nächsten 90 Tagen.", vm.EmptyMessage);
    }

    [Fact]
    public async Task Missing_launches_are_mentioned()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar(launches: false) });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("Raketenstarts sind gerade nicht verfügbar.", vm.LaunchesHint);
    }

    [Fact]
    public async Task Api_error_is_shown()
    {
        var vm = ViewModel(new FakeApi { Error = new ApiException("Server nicht erreichbar.") });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("Server nicht erreichbar.", vm.ErrorMessage);
        Assert.Empty(vm.Events);
    }
}
