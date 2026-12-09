using Rascio.App.Core.Api;
using Rascio.App.Core.Reminders;
using Rascio.App.Core.ViewModels;

namespace Rascio.App.Core.Tests;

public class CalendarViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeReminderStore _store = new();
    private FakeScheduler _scheduler = new();

    private CalendarViewModel ViewModel(FakeApi api) =>
        new(api, new ReminderService(_store, _scheduler, new FixedClock(Now), Samples.Berlin), Samples.Berlin, new FixedClock(Now));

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
    public async Task Events_carry_a_type_glyph()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("🚀", vm.Events.Single(e => e.Type == "RocketLaunch").TypeGlyph);
        Assert.Equal("☄️", vm.Events.Single(e => e.Type == "MeteorShower").TypeGlyph);
        Assert.Equal("🌕", vm.Events.Single(e => e.Type == "FullMoon").TypeGlyph);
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

    [Fact]
    public async Task Toggling_sets_a_reminder_and_says_when_it_comes()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });
        await vm.RefreshCommand.ExecuteAsync(null);
        var geminids = vm.Events[1];

        await vm.ToggleReminderCommand.ExecuteAsync(geminids);

        Assert.True(geminids.HasReminder);
        Assert.Equal("Erinnerung kommt So. 13.12. um 21:00 Uhr.", vm.StatusMessage);
        Assert.Single(_store.GetAll());
    }

    [Fact]
    public async Task Toggling_again_removes_the_reminder()
    {
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });
        await vm.RefreshCommand.ExecuteAsync(null);
        var fullMoon = vm.Events[2];

        await vm.ToggleReminderCommand.ExecuteAsync(fullMoon);
        await vm.ToggleReminderCommand.ExecuteAsync(fullMoon);

        Assert.False(fullMoon.HasReminder);
        Assert.Equal("Erinnerung entfernt.", vm.StatusMessage);
        Assert.Empty(_store.GetAll());
    }

    [Fact]
    public async Task Denied_permission_is_explained()
    {
        _scheduler = new FakeScheduler(allowed: false);
        var vm = ViewModel(new FakeApi { Calendar = Samples.Calendar() });
        await vm.RefreshCommand.ExecuteAsync(null);

        await vm.ToggleReminderCommand.ExecuteAsync(vm.Events[2]);

        Assert.False(vm.Events[2].HasReminder);
        Assert.Equal("Benachrichtigungen sind nicht erlaubt. Bitte in den Android-Einstellungen für Rascio erlauben.",
            vm.StatusMessage);
    }

    [Fact]
    public async Task Existing_reminders_are_shown_after_loading()
    {
        var first = ViewModel(new FakeApi { Calendar = Samples.Calendar() });
        await first.RefreshCommand.ExecuteAsync(null);
        await first.ToggleReminderCommand.ExecuteAsync(first.Events[2]);

        var second = ViewModel(new FakeApi { Calendar = Samples.Calendar() });
        await second.RefreshCommand.ExecuteAsync(null);

        Assert.True(second.Events[2].HasReminder);
        Assert.False(second.Events[0].HasReminder);
    }

    [Fact]
    public async Task Loading_moves_reminders_of_postponed_launches()
    {
        var api = new FakeApi { Calendar = Samples.Calendar() };
        var vm = ViewModel(api);
        await vm.RefreshCommand.ExecuteAsync(null);
        await vm.ToggleReminderCommand.ExecuteAsync(vm.Events[0]);

        var later = Samples.Calendar().Events[0] with { Start = new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero) };
        api.Calendar = new Rascio.Contracts.Calendar.CalendarDto([later], true);
        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(later.Start.AddMinutes(-30), Assert.Single(_store.GetAll()).NotifyAt);
    }
}
