using System.Text.Json;
using Rascio.App.Core.Reminders;

namespace Rascio.App.Services;

/// <summary>Gesetzte Erinnerungen als JSON in den Preferences. Auch der Boot-Receiver liest von hier.</summary>
public sealed class PreferencesReminderStore : IReminderStore
{
    private const string Key = "reminders";

    public IReadOnlyList<Reminder> GetAll()
    {
        var json = Preferences.Default.Get(Key, "");
        if (string.IsNullOrEmpty(json)) return [];

        try
        {
            return JsonSerializer.Deserialize<List<Reminder>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public void Save(Reminder reminder) =>
        Write(GetAll().Where(r => r.EventId != reminder.EventId).Append(reminder).ToList());

    public void Remove(string eventId) => Write(GetAll().Where(r => r.EventId != eventId).ToList());

    private static void Write(List<Reminder> reminders) =>
        Preferences.Default.Set(Key, JsonSerializer.Serialize(reminders));
}
