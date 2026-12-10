namespace Rascio.App.Core.Places;

/// <summary>Gespeicherter Beobachtungsort, z. B. ein dunkler Platz am Stadtrand.</summary>
public sealed record Place(Guid Id, string Name, double Latitude, double Longitude, int Bortle);

/// <summary>Einstellungen der App. In MAUI ueber Preferences gespeichert.</summary>
public interface IAppSettings
{
    /// <summary>Adresse der API. Ein leerer Wert setzt sie auf die Standardadresse zurueck.</summary>
    string ApiBaseUrl { get; set; }

    /// <summary>Gewaehlter gespeicherter Ort; null bedeutet aktueller GPS-Standort.</summary>
    Guid? SelectedPlaceId { get; set; }

    /// <summary>Bortle-Klasse, die fuer den GPS-Standort verwendet wird.</summary>
    int CurrentLocationBortle { get; set; }
}

public interface IPlaceRepository
{
    IReadOnlyList<Place> GetAll();
    void Upsert(Place place);
    void Delete(Guid id);
}

public interface ILocationService
{
    /// <summary>Aktuelle Position oder null, wenn kein Zugriff erlaubt ist oder kein Signal da ist.</summary>
    Task<(double Latitude, double Longitude)?> GetCurrentAsync(CancellationToken ct);
}

public sealed record ResolvedLocation(string Name, double Latitude, double Longitude, int Bortle);

public sealed class LocationUnavailableException() : Exception("Standort nicht verfügbar.");

/// <summary>Entscheidet, fuer welchen Ort der Score abgefragt wird: gewaehlter Ort oder GPS.</summary>
public sealed class LocationResolver(IAppSettings settings, IPlaceRepository places, ILocationService location)
{
    public const string CurrentLocationName = "Aktueller Standort";

    public async Task<ResolvedLocation> ResolveAsync(CancellationToken ct)
    {
        if (settings.SelectedPlaceId is Guid id && places.GetAll().FirstOrDefault(p => p.Id == id) is { } place)
            return new ResolvedLocation(place.Name, place.Latitude, place.Longitude, place.Bortle);

        var position = await location.GetCurrentAsync(ct) ?? throw new LocationUnavailableException();
        return new ResolvedLocation(CurrentLocationName, position.Latitude, position.Longitude, settings.CurrentLocationBortle);
    }
}
