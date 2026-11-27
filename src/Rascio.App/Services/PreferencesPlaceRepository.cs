using System.Text.Json;
using Rascio.App.Core.Places;

namespace Rascio.App.Services;

/// <summary>Gespeicherte Orte als JSON in den Preferences. Fuer eine Handvoll Orte reicht das voellig.</summary>
public sealed class PreferencesPlaceRepository : IPlaceRepository
{
    private const string Key = "places";

    public IReadOnlyList<Place> GetAll()
    {
        var json = Preferences.Default.Get(Key, "");
        if (string.IsNullOrEmpty(json)) return [];

        try
        {
            return JsonSerializer.Deserialize<List<Place>>(json) ?? [];
        }
        catch (JsonException)
        {
            return []; // Beschaedigte Daten nicht zum Absturz werden lassen.
        }
    }

    public void Upsert(Place place)
    {
        var all = GetAll().Where(p => p.Id != place.Id).Append(place).ToList();
        Save(all);
    }

    public void Delete(Guid id) => Save(GetAll().Where(p => p.Id != id).ToList());

    private static void Save(List<Place> places) =>
        Preferences.Default.Set(Key, JsonSerializer.Serialize(places));
}
