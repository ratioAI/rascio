using Rascio.Contracts.Calendar;

namespace Rascio.App.Core.Reminders;

/// <summary>Eine geplante Erinnerung. NotificationId ist pro Ereignis stabil, damit sie sich spaeter abbrechen laesst.</summary>
public sealed record Reminder(
    string EventId, int NotificationId, string Title, string Body, DateTimeOffset NotifyAt, DateTimeOffset EventStart);

/// <summary>Speichert gesetzte Erinnerungen dauerhaft (in der App: Preferences).</summary>
public interface IReminderStore
{
    IReadOnlyList<Reminder> GetAll();
    void Save(Reminder reminder);
    void Remove(string eventId);
}

/// <summary>Plattform-Teil: lokale Benachrichtigung zu einem Zeitpunkt anzeigen (Android: AlarmManager).</summary>
public interface INotificationScheduler
{
    /// <summary>Fragt bei Bedarf nach der Erlaubnis fuer Benachrichtigungen. False, wenn abgelehnt.</summary>
    Task<bool> EnsurePermissionAsync();

    void Schedule(Reminder reminder);
    void Cancel(int notificationId);
}

public enum ReminderOutcome { Set, Removed, PermissionDenied, TooLate }

public sealed record ReminderResult(ReminderOutcome Outcome, DateTimeOffset? NotifyAt = null);

/// <summary>
/// Erinnerungen an Kalender-Ereignisse, komplett auf dem Geraet: kein Server, kein Firebase.
/// Standard: 30 Minuten vorher. Meteorschauer haben kein genaues Maximum, dort kommt die Erinnerung
/// am Vorabend um 21 Uhr Ortszeit.
/// </summary>
public sealed class ReminderService(IReminderStore store, INotificationScheduler scheduler, TimeProvider clock, TimeZoneInfo zone)
{
    public static readonly TimeSpan LeadTime = TimeSpan.FromMinutes(30);
    private const int MeteorShowerReminderHour = 21;

    public bool IsSet(string eventId) => store.GetAll().Any(r => r.EventId == eventId);

    public async Task<ReminderResult> ToggleAsync(SkyEventDto e)
    {
        if (IsSet(e.Id))
        {
            scheduler.Cancel(NotificationIdFor(e.Id));
            store.Remove(e.Id);
            return new ReminderResult(ReminderOutcome.Removed);
        }

        var reminder = Plan(e);
        if (reminder.NotifyAt <= clock.GetUtcNow())
            return new ReminderResult(ReminderOutcome.TooLate);

        if (!await scheduler.EnsurePermissionAsync())
            return new ReminderResult(ReminderOutcome.PermissionDenied);

        scheduler.Schedule(reminder);
        store.Save(reminder);
        return new ReminderResult(ReminderOutcome.Set, reminder.NotifyAt);
    }

    /// <summary>
    /// Gleicht gesetzte Erinnerungen mit frischen Kalenderdaten ab: verschobene Raketenstarts bekommen
    /// eine neue Uhrzeit, Erinnerungen an vergangene Ereignisse werden vergessen.
    /// </summary>
    public void Sync(IEnumerable<SkyEventDto> events)
    {
        var now = clock.GetUtcNow();
        var byId = events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());

        foreach (var reminder in store.GetAll())
        {
            if (reminder.EventStart < now)
            {
                store.Remove(reminder.EventId);
                continue;
            }

            if (byId.TryGetValue(reminder.EventId, out var current) && current.Start != reminder.EventStart)
            {
                var moved = Plan(current);
                scheduler.Cancel(reminder.NotificationId);
                if (moved.NotifyAt > now) scheduler.Schedule(moved);
                store.Save(moved);
            }
        }
    }

    /// <summary>Nach einem Neustart des Handys sind alle Alarme weg: alle zukuenftigen neu planen.</summary>
    public void RescheduleAll()
    {
        var now = clock.GetUtcNow();
        foreach (var reminder in store.GetAll().Where(r => r.NotifyAt > now))
            scheduler.Schedule(reminder);
    }

    /// <summary>
    /// Stabile, positive ID aus der Ereignis-ID (FNV-1a). string.GetHashCode ist pro Prozess zufaellig
    /// und taugt deshalb nicht: nach einem Neustart liesse sich die Benachrichtigung nicht mehr abbrechen.
    /// </summary>
    public static int NotificationIdFor(string eventId)
    {
        unchecked
        {
            var hash = 2166136261u;
            foreach (var c in eventId)
            {
                hash ^= c;
                hash *= 16777619u;
            }

            return (int)(hash & 0x7FFFFFFF) | 1; // nie 0
        }
    }

    private Reminder Plan(SkyEventDto e)
    {
        var (notifyAt, when) = e.Type == "MeteorShower"
            ? (EveningBefore(e.Start), "Heute Nacht")
            : (e.Start - LeadTime, $"In {LeadTime.TotalMinutes:0} Minuten");

        return new Reminder(e.Id, NotificationIdFor(e.Id), e.Title, $"{when}: {e.Description}", notifyAt, e.Start);
    }

    // Maximum am Tag D (UTC-Datum) = Nacht vom Vortag auf D. Erinnerung am Vortag um 21 Uhr Ortszeit.
    private DateTimeOffset EveningBefore(DateTimeOffset peak)
    {
        var day = peak.UtcDateTime.Date.AddDays(-1);
        var local = new DateTime(day.Year, day.Month, day.Day, MeteorShowerReminderHour, 0, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
