using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Places;

namespace Rascio.App.Core.ViewModels;

/// <summary>Eine Zeile der 7-Tage-Vorschau. Hours ist der Mini-Verlauf, leer bei aelteren API-Versionen.</summary>
public sealed record NightItem(
    string DayText, int Score, ScoreRating Rating, string RatingLabel, string Reason, string BestTimeText, bool IsBest,
    IReadOnlyList<HourItem> Hours)
{
    public bool HasHours => Hours.Count > 0;
}

/// <summary>7-Tage-Vorschau mit hervorgehobener bester Nacht.</summary>
public sealed class WeekViewModel : ObservableObject
{
    private readonly IRascioApi _api;
    private readonly LocationResolver _resolver;
    private readonly TimeZoneInfo _zone;

    private bool _isBusy;
    private string _placeName = "";
    private string? _errorMessage;

    public WeekViewModel(IRascioApi api, LocationResolver resolver, TimeZoneInfo zone)
    {
        _api = api;
        _resolver = resolver;
        _zone = zone;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public ObservableCollection<NightItem> Nights { get; } = [];

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public string PlaceName { get => _placeName; private set => SetProperty(ref _placeName, value); }
    public string? ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var location = await _resolver.ResolveAsync(CancellationToken.None);
            var week = await _api.GetWeekAsync(location.Latitude, location.Longitude, location.Bortle, CancellationToken.None);

            PlaceName = location.Name;
            var best = week.Nights.Count > 0 ? week.Nights.MaxBy(n => n.Score) : null;

            Nights.Clear();
            foreach (var n in week.Nights)
            {
                var rating = ScoreText.Rate(n.Score);
                Nights.Add(new NightItem(
                    ScoreText.Day(n.NightStart, _zone), n.Score, rating, ScoreText.Label(rating), n.Reason,
                    $"ab {ScoreText.Time(n.BestWindowStart, _zone)} Uhr",
                    IsBest: ReferenceEquals(n, best) && n.Score > 0,
                    Hours: (n.HourScores ?? []).Select(s => new HourItem("", s, ScoreText.Rate(s), Highlight: false)).ToList()));
            }
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
        catch (LocationUnavailableException)
        {
            ShowError(TonightViewModel.LocationMissingMessage);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowError(string message)
    {
        ErrorMessage = message;
        Nights.Clear();
    }
}
