using Rascio.App.Core.Reminders;
using Rascio.Contracts.Calendar;

namespace Rascio.App.Core.Tests;

internal sealed class FakeReminderStore : IReminderStore
{
    private readonly List<Reminder> _items = [];

    public IReadOnlyList<Reminder> GetAll() => _items.ToList();

    public void Save(Reminder reminder)
    {
        _items.RemoveAll(r => r.EventId == reminder.EventId);
        _items.Add(reminder);
    }

    public void Remove(string eventId) => _items.RemoveAll(r => r.EventId == eventId);
}

internal sealed class FakeScheduler(bool allowed = true) : INotificationScheduler
{
    public Dictionary<int, Reminder> Scheduled { get; } = [];
    public List<int> Cancelled { get; } = [];

    public Task<bool> EnsurePermissionAsync() => Task.FromResult(allowed);

    public void Schedule(Reminder reminder) => Scheduled[reminder.NotificationId] = reminder;

    public void Cancel(int notificationId)
    {
        Scheduled.Remove(notificationId);
        Cancelled.Add(notificationId);
    }
}

public class ReminderServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeReminderStore _store = new();
    private FakeScheduler _scheduler = new();

    private ReminderService Service(DateTimeOffset? now = null) =>
        new(_store, _scheduler, new FixedClock(now ?? Now), Samples.Berlin);

    private static SkyEventDto FullMoon => new("moon-full-2026-12-24", "FullMoon", "Vollmond", "Heller Mond.",
        new DateTimeOffset(2026, 12, 24, 1, 28, 0, TimeSpan.Zero), null, null);

    private static SkyEventDto Geminids => new("meteor-geminiden-2026", "MeteorShower", "Geminiden",
        "Bis zu 150 Meteore pro Stunde.", new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero), null, null);

    private static SkyEventDto Launch(DateTimeOffset start) =>
        new("launch-1", "RocketLaunch", "Falcon 9 | Starlink", "SpaceX", start, null, null);

    [Fact]
    public async Task Reminder_fires_30_minutes_before_the_event()
    {
        var service = Service();

        var result = await service.ToggleAsync(FullMoon);

        Assert.Equal(ReminderOutcome.Set, result.Outcome);
        Assert.Equal(FullMoon.Start.AddMinutes(-30), result.NotifyAt);
        var scheduled = Assert.Single(_scheduler.Scheduled.Values);
        Assert.Equal("Vollmond", scheduled.Title);
        Assert.Equal("In 30 Minuten: Heller Mond.", scheduled.Body);
        Assert.True(service.IsSet(FullMoon.Id));
    }

    [Fact]
    public async Task Meteor_shower_reminder_fires_at_9_pm_the_evening_before()
    {
        var result = await Service().ToggleAsync(Geminids);

        // 13.12. 21:00 Berlin = 20:00 UTC
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 20, 0, 0, TimeSpan.Zero), result.NotifyAt);
        Assert.Equal("Heute Nacht: Bis zu 150 Meteore pro Stunde.", _scheduler.Scheduled.Values.Single().Body);
    }

    [Fact]
    public async Task Second_toggle_removes_the_reminder()
    {
        var service = Service();
        await service.ToggleAsync(FullMoon);

        var result = await service.ToggleAsync(FullMoon);

        Assert.Equal(ReminderOutcome.Removed, result.Outcome);
        Assert.Empty(_scheduler.Scheduled);
        Assert.Single(_scheduler.Cancelled);
        Assert.False(service.IsSet(FullMoon.Id));
    }

    [Fact]
    public async Task Missing_permission_sets_nothing()
    {
        _scheduler = new FakeScheduler(allowed: false);

        var result = await Service().ToggleAsync(FullMoon);

        Assert.Equal(ReminderOutcome.PermissionDenied, result.Outcome);
        Assert.Empty(_store.GetAll());
    }

    [Fact]
    public async Task Event_too_close_cannot_be_reminded()
    {
        var result = await Service().ToggleAsync(Launch(Now.AddMinutes(10)));

        Assert.Equal(ReminderOutcome.TooLate, result.Outcome);
        Assert.Empty(_scheduler.Scheduled);
    }

    [Fact]
    public void Notification_ids_are_stable_positive_and_distinct()
    {
        var a = ReminderService.NotificationIdFor("moon-full-2026-12-24");
        var b = ReminderService.NotificationIdFor("moon-full-2026-12-24");
        var c = ReminderService.NotificationIdFor("meteor-geminiden-2026");

        Assert.Equal(a, b);
        Assert.True(a > 0);
        Assert.True(a != c);
    }

    [Fact]
    public async Task Sync_moves_the_reminder_when_a_launch_is_postponed()
    {
        var service = Service();
        await service.ToggleAsync(Launch(Now.AddDays(1)));

        service.Sync([Launch(Now.AddDays(2))]);

        var reminder = Assert.Single(_store.GetAll());
        Assert.Equal(Now.AddDays(2).AddMinutes(-30), reminder.NotifyAt);
        Assert.Equal(Now.AddDays(2).AddMinutes(-30), _scheduler.Scheduled.Values.Single().NotifyAt);
    }

    [Fact]
    public async Task Sync_forgets_reminders_of_past_events()
    {
        await Service().ToggleAsync(FullMoon);
        var afterwards = Service(now: FullMoon.Start.AddHours(1));

        afterwards.Sync([]);

        Assert.Empty(_store.GetAll());
    }

    [Fact]
    public async Task Reschedule_all_restores_only_future_reminders()
    {
        await Service().ToggleAsync(Geminids);
        await Service().ToggleAsync(FullMoon);
        _scheduler.Scheduled.Clear(); // Neustart: alle Alarme sind weg

        Service(now: new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero)).RescheduleAll();

        Assert.Equal("Vollmond", Assert.Single(_scheduler.Scheduled.Values).Title);
    }
}
