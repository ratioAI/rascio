using Rascio.App.Core.Places;
using Rascio.App.Core.ViewModels;

namespace Rascio.App.Core.Tests;

public class PlacesViewModelTests
{
    private readonly FakeSettings _settings = new();
    private readonly FakePlaces _places = new();
    private readonly FakeLocation _gps = new((51.3397, 12.3731));

    private PlacesViewModel ViewModel() => new(_settings, _places, _gps);

    [Fact]
    public void Load_lists_current_location_first_and_marks_it_selected()
    {
        _places.Upsert(new Place(Guid.NewGuid(), "Garten", 51.3, 12.4, 5));
        var vm = ViewModel();

        vm.Load();

        Assert.Equal(2, vm.Places.Count);
        Assert.True(vm.Places[0].IsCurrentLocation);
        Assert.True(vm.Places[0].IsSelected);
        Assert.False(vm.Places[1].IsSelected);
    }

    [Fact]
    public void Selecting_a_place_stores_it()
    {
        var garden = new Place(Guid.NewGuid(), "Garten", 51.3, 12.4, 5);
        _places.Upsert(garden);
        var vm = ViewModel();
        vm.Load();

        vm.SelectCommand.Execute(vm.Places[1]);

        Assert.Equal(garden.Id, _settings.SelectedPlaceId);
        Assert.True(vm.Places[1].IsSelected);
        Assert.False(vm.Places[0].IsSelected);
    }

    [Fact]
    public void Selecting_current_location_clears_the_stored_place()
    {
        _settings.SelectedPlaceId = Guid.NewGuid();
        var vm = ViewModel();
        vm.Load();

        vm.SelectCommand.Execute(vm.Places[0]);

        Assert.Null(_settings.SelectedPlaceId);
    }

    [Fact]
    public async Task Adding_saves_the_gps_position_rounded_to_about_one_kilometer()
    {
        var vm = ViewModel();
        vm.Load();
        vm.NewPlaceName = "  Dahlener Heide ";
        vm.NewPlaceBortle = 3;

        await vm.AddCurrentLocationCommand.ExecuteAsync(null);

        var saved = Assert.Single(_places.GetAll());
        Assert.Equal("Dahlener Heide", saved.Name);
        Assert.Equal(51.34, saved.Latitude, 6);
        Assert.Equal(12.37, saved.Longitude, 6);
        Assert.Equal(3, saved.Bortle);
        Assert.Equal(2, vm.Places.Count);
        Assert.Equal("", vm.NewPlaceName);
    }

    [Fact]
    public async Task Adding_without_name_is_rejected()
    {
        var vm = ViewModel();
        vm.NewPlaceName = "   ";

        await vm.AddCurrentLocationCommand.ExecuteAsync(null);

        Assert.Empty(_places.GetAll());
        Assert.Equal("Bitte einen Namen eingeben.", vm.ErrorMessage);
    }

    [Fact]
    public async Task Adding_without_gps_is_explained()
    {
        _gps.Position = null;
        var vm = ViewModel();
        vm.NewPlaceName = "Feld";

        await vm.AddCurrentLocationCommand.ExecuteAsync(null);

        Assert.Empty(_places.GetAll());
        Assert.Equal("Standort nicht verfügbar. Bitte den Standortzugriff erlauben.", vm.ErrorMessage);
    }

    [Fact]
    public void Deleting_the_selected_place_falls_back_to_current_location()
    {
        var garden = new Place(Guid.NewGuid(), "Garten", 51.3, 12.4, 5);
        _places.Upsert(garden);
        _settings.SelectedPlaceId = garden.Id;
        var vm = ViewModel();
        vm.Load();

        vm.DeleteCommand.Execute(vm.Places[1]);

        Assert.Empty(_places.GetAll());
        Assert.Null(_settings.SelectedPlaceId);
        Assert.Single(vm.Places);
        Assert.True(vm.Places[0].IsSelected);
    }

    [Fact]
    public void Current_location_cannot_be_deleted()
    {
        var vm = ViewModel();
        vm.Load();

        vm.DeleteCommand.Execute(vm.Places[0]);

        Assert.Single(vm.Places);
    }
}
