using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.Contracts.Calendar;

namespace Rascio.App.Core.ViewModels;

/// <summary>Ein Eintrag der Kalenderliste, fertig fuer die Anzeige.</summary>
public sealed record EventItem(string DayText, string TimeText, string Title, string Description, string TypeLabel, string Type);

/// <summary>Filter-Chip. Types null bedeutet alle Typen.</summary>
public sealed record CalendarFilter(string Label, IReadOnlySet<string>? Types);

/// <summary>Weltraum-Kalender der naechsten 90 Tage. Gefiltert wird lokal, ohne neue Anfrage.</summary>
public sealed class CalendarViewModel : ObservableObject
{
    public const int DaysAhead = 90;

    private readonly IRascioApi _api;
    private readonly TimeZoneInfo _zone;
    private readonly TimeProvider _clock;
    private List<SkyEventDto> _all = [];

    private CalendarFilter _selectedFilter;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _emptyMessage;
    private string? _launchesHint;

    public CalendarViewModel(IRascioApi api, TimeZoneInfo zone, TimeProvider clock)
    {
        _api = api;
        _zone = zone;
        _clock = clock;
        _selectedFilter = Filters[0];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public IReadOnlyList<CalendarFilter> Filters { get; } =
    [
        new("Alle", null),
        new("Mond", new HashSet<string> { "FullMoon", "NewMoon" }),
        new("Finsternisse", new HashSet<string> { "LunarEclipse", "SolarEclipse" }),
        new("Meteore", new HashSet<string> { "MeteorShower" }),
        new("Planeten", new HashSet<string> { "Opposition" }),
        new("Raketenstarts", new HashSet<string> { "RocketLaunch" }),
    ];

    public IAsyncRelayCommand RefreshCommand { get; }
    public ObservableCollection<EventItem> Events { get; } = [];

    public CalendarFilter SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (SetProperty(ref _selectedFilter, value ?? Filters[0]))
                ApplyFilter();
        }
    }

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public string? ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string? EmptyMessage { get => _emptyMessage; private set => SetProperty(ref _emptyMessage, value); }
    public string? LaunchesHint { get => _launchesHint; private set => SetProperty(ref _launchesHint, value); }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var from = _clock.GetUtcNow();
            var calendar = await _api.GetEventsAsync(from, from.AddDays(DaysAhead), CancellationToken.None);

            _all = calendar.Events.ToList();
            LaunchesHint = calendar.LaunchesAvailable ? null : "Raketenstarts sind gerade nicht verfügbar.";
            ApplyFilter();
        }
        catch (ApiException ex)
        {
            _all = [];
            Events.Clear();
            EmptyMessage = null;
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilter()
    {
        Events.Clear();
        foreach (var e in _all.Where(e => SelectedFilter.Types is null || SelectedFilter.Types.Contains(e.Type)))
            Events.Add(ToItem(e));

        EmptyMessage = Events.Count == 0 && ErrorMessage is null
            ? (SelectedFilter.Types is null
                ? $"Keine Ereignisse in den nächsten {DaysAhead} Tagen."
                : $"Keine Ereignisse dieser Art in den nächsten {DaysAhead} Tagen.")
            : null;
    }

    private EventItem ToItem(SkyEventDto e)
    {
        // Meteorschauer haben kein genaues Maximum: angezeigt wird die Nacht, ohne Uhrzeit.
        if (e.Type == "MeteorShower")
        {
            var date = e.Start.UtcDateTime.ToString("dd.MM.", System.Globalization.CultureInfo.InvariantCulture);
            return new EventItem($"Nacht zum {date}", "", e.Title, e.Description, TypeLabel(e.Type), e.Type);
        }

        return new EventItem(ScoreText.Day(e.Start, _zone), $"{ScoreText.Time(e.Start, _zone)} Uhr",
            e.Title, e.Description, TypeLabel(e.Type), e.Type);
    }

    private static string TypeLabel(string type) => type switch
    {
        "FullMoon" => "Vollmond",
        "NewMoon" => "Neumond",
        "LunarEclipse" => "Mondfinsternis",
        "SolarEclipse" => "Sonnenfinsternis",
        "MeteorShower" => "Meteore",
        "Opposition" => "Planet",
        "Season" => "Jahreszeit",
        "RocketLaunch" => "Raketenstart",
        _ => type,
    };
}
