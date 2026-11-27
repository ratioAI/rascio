using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;

namespace Rascio.App.Core.ViewModels;

/// <summary>Ein Eintrag in der Ortsliste. Der erste ist immer der aktuelle GPS-Standort.</summary>
public sealed class PlaceItem(Guid? id, string name, string detailText) : ObservableObject
{
    private bool _isSelected;

    public Guid? Id { get; } = id;
    public string Name { get; } = name;
    public string DetailText { get; } = detailText;
    public bool IsCurrentLocation => Id is null;
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
}

/// <summary>Orte verwalten: GPS oder gespeicherte Orte waehlen, neue Orte am aktuellen Standort anlegen.</summary>
public sealed class PlacesViewModel : ObservableObject
{
    private readonly IAppSettings _settings;
    private readonly IPlaceRepository _places;
    private readonly ILocationService _location;

    private string _newPlaceName = "";
    private int _newPlaceBortle = 4;
    private string? _errorMessage;

    public PlacesViewModel(IAppSettings settings, IPlaceRepository places, ILocationService location)
    {
        _settings = settings;
        _places = places;
        _location = location;
        SelectCommand = new RelayCommand<PlaceItem>(Select);
        DeleteCommand = new RelayCommand<PlaceItem>(Delete);
        AddCurrentLocationCommand = new AsyncRelayCommand(AddCurrentLocationAsync);
    }

    public ObservableCollection<PlaceItem> Places { get; } = [];
    public IReadOnlyList<BortleOption> BortleOptions => BortleText.Options;

    public IRelayCommand<PlaceItem> SelectCommand { get; }
    public IRelayCommand<PlaceItem> DeleteCommand { get; }
    public IAsyncRelayCommand AddCurrentLocationCommand { get; }

    public string NewPlaceName { get => _newPlaceName; set => SetProperty(ref _newPlaceName, value); }
    public int NewPlaceBortle { get => _newPlaceBortle; set => SetProperty(ref _newPlaceBortle, Math.Clamp(value, 1, 9)); }
    public string? ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }

    public void Load()
    {
        Places.Clear();
        Places.Add(new PlaceItem(null, LocationResolver.CurrentLocationName,
            $"per GPS · Bortle {_settings.CurrentLocationBortle}"));

        foreach (var p in _places.GetAll().OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase))
            Places.Add(new PlaceItem(p.Id, p.Name, string.Create(CultureInfo.InvariantCulture,
                $"{p.Latitude:0.00}, {p.Longitude:0.00} · Bortle {p.Bortle}")));

        var selectedExists = Places.Any(i => i.Id is not null && i.Id == _settings.SelectedPlaceId);
        foreach (var item in Places)
            item.IsSelected = selectedExists ? item.Id == _settings.SelectedPlaceId : item.IsCurrentLocation;
    }

    private void Select(PlaceItem? item)
    {
        if (item is null) return;
        _settings.SelectedPlaceId = item.Id;
        foreach (var p in Places) p.IsSelected = ReferenceEquals(p, item);
    }

    private void Delete(PlaceItem? item)
    {
        if (item?.Id is not Guid id) return; // Der GPS-Standort laesst sich nicht loeschen.

        _places.Delete(id);
        if (_settings.SelectedPlaceId == id)
            _settings.SelectedPlaceId = null;
        Load();
    }

    private async Task AddCurrentLocationAsync()
    {
        var name = NewPlaceName.Trim();
        if (name.Length == 0)
        {
            ErrorMessage = "Bitte einen Namen eingeben.";
            return;
        }

        var position = await _location.GetCurrentAsync(CancellationToken.None);
        if (position is null)
        {
            ErrorMessage = "Standort nicht verfügbar. Bitte den Standortzugriff erlauben.";
            return;
        }

        // Auf zwei Nachkommastellen (etwa 1 km) gerundet: genau genug fuer den Himmel, schont die Privatsphaere.
        _places.Upsert(new Place(Guid.NewGuid(), name,
            Math.Round(position.Value.Latitude, 2), Math.Round(position.Value.Longitude, 2), NewPlaceBortle));

        NewPlaceName = "";
        ErrorMessage = null;
        Load();
    }
}
