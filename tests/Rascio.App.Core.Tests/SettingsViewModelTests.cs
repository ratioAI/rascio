using Rascio.App.Core.ViewModels;

namespace Rascio.App.Core.Tests;

public class SettingsViewModelTests
{
    [Fact]
    public void Load_shows_stored_values()
    {
        var settings = new FakeSettings { ApiBaseUrl = "http://10.0.0.5:8080/", CurrentLocationBortle = 6 };
        var vm = new SettingsViewModel(settings);

        vm.Load();

        Assert.Equal("http://10.0.0.5:8080/", vm.ApiBaseUrl);
        Assert.Equal(6, vm.CurrentLocationBortle);
    }

    [Fact]
    public void Save_stores_trimmed_values()
    {
        var settings = new FakeSettings();
        var vm = new SettingsViewModel(settings) { ApiBaseUrl = "  https://rascio.example.de  ", CurrentLocationBortle = 7 };

        vm.SaveCommand.Execute(null);

        Assert.Equal("https://rascio.example.de", settings.ApiBaseUrl);
        Assert.Equal(7, settings.CurrentLocationBortle);
        Assert.Equal("Gespeichert", vm.StatusMessage);
    }

    [Fact]
    public void Save_leaves_the_address_alone_when_only_the_bortle_class_changes()
    {
        var settings = new FakeSettings();
        var vm = new SettingsViewModel(settings);
        vm.Load();
        vm.CurrentLocationBortle = 7;

        vm.SaveCommand.Execute(null);

        Assert.Equal(0, settings.ApiBaseUrlWrites);
        Assert.Equal(7, settings.CurrentLocationBortle);
        Assert.Equal("Gespeichert", vm.StatusMessage);
    }

    [Fact]
    public void Save_with_an_empty_address_returns_to_the_standard_address()
    {
        var settings = new FakeSettings();
        var vm = new SettingsViewModel(settings);
        vm.Load();
        vm.ApiBaseUrl = "  ";

        vm.SaveCommand.Execute(null);

        Assert.Equal(FakeSettings.StandardApiBaseUrl, settings.ApiBaseUrl);
        Assert.Equal(FakeSettings.StandardApiBaseUrl, vm.ApiBaseUrl);
        Assert.Equal("Gespeichert", vm.StatusMessage);
    }

    [Theory]
    [InlineData("rascio.example.de")]
    [InlineData("ftp://rascio.example.de")]
    public void Save_rejects_invalid_addresses(string address)
    {
        var settings = new FakeSettings { ApiBaseUrl = "http://alt:8080/" };
        var vm = new SettingsViewModel(settings) { ApiBaseUrl = address };

        vm.SaveCommand.Execute(null);

        Assert.Equal("http://alt:8080/", settings.ApiBaseUrl);
        Assert.Equal("Bitte eine Adresse wie http://192.168.0.10:8080 eingeben.", vm.StatusMessage);
    }
}
