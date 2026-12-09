using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rascio.App.Core.Api;
using Rascio.App.Core.Formatting;
using Rascio.App.Core.Reminders;
using Rascio.Contracts.Calendar;

namespace Rascio.App.Core.ViewModels;

/// <summary>Ein Eintrag der Kalenderliste, fertig fuer die Anzeige. HasReminder aendert sich live.</summary>
public sealed class EventItem(SkyEventDto source, string dayText, string timeText, string typeLabel) : ObservableObject
{
    private bool _hasReminder;

    public SkyEventDto Source { get; } = source;
    public string DayText { get; } = dayText;
    public string TimeText { get; } = timeText;
    public string Title => Source.Title;
    public string Description => Source.Description;
    public string TypeLabel { get; } = typeLabel;
    public string Type => Source.Type;

    /// <summary>Symbol vor dem Typ-Chip.</summary>
    public string TypeGlyph => Source.Type switch
    {
        "FullMoon" => "🌕",
        "NewMoon" => "🌑",
        "LunarEclipse" => "🌘",
        "SolarEclipse" => "🌗",
        "MeteorShower" => "☄️",
        "Opposition" => "🪐",
        "Season" => "🌍",
        "RocketLaunch" => "🚀",
        _ => "✦",
    };
    public bool HasReminder { get => _hasReminder; set => SetProperty(ref _hasReminder, value); }
}

/// <summary>Filter-Chip. Types null bedeutet alle Typen.</summary>
public sealed record CalendarFilter(string Label, IReadOnlySet<string>? Types);

/// <summary>Weltraum-Kalender der naechsten 90 Tage. Gefiltert wird lokal, ohne neue Anfrage.</summary>
public sealed class CalendarViewModel : ObservableObject
{
    public const int DaysAhead = 90;

    private readonly IRascioApi _api;
    private readonly ReminderService _reminders;
    private readonly TimeZoneInfo _zone;
    private readonly TimeProvider _clock;
    private List<SkyEventDto> _all = [];

    private CalendarFilter _selectedFilter;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _emptyMessage;
    private string? _launchesHint;
    private string? _statusMessage;

    public CalendarViewModel(IRascioApi api, ReminderService reminders, TimeZoneInfo zone, TimeProvider clock)
    {
        _api = api;
        _reminders = reminders;
        _zone = zone;
        _clock = clock;
        _selectedFilter = Filters[0];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ToggleReminderCommand = new AsyncRelayCommand<EventItem>(ToggleReminderAsync);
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
    public IAsyncRelayCommand<EventItem> ToggleReminderCommand { get; }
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
    public string? StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var from = _clock.GetUtcNow();
            var calendar = await _api.GetEventsAsync(from, from.AddDays(DaysAhead), CancellationToken.None);

            _all = calendar.Events.ToList();
            _reminders.Sync(_all); // verschobene Starts nachziehen, alte Erinnerungen vergessen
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

    private async Task ToggleReminderAsync(EventItem? item)
    {
        if (item is null) return;

        var result = await _reminders.ToggleAsync(item.Source);
        item.HasReminder = _reminders.IsSet(item.Source.Id);
        StatusMessage = result.Outcome switch
        {
            ReminderOutcome.Set when result.NotifyAt is { } at =>
                $"Erinnerung kommt {ScoreText.Day(at, _zone)} um {ScoreText.Time(at, _zone)} Uhr.",
            ReminderOutcome.Removed => "Erinnerung entfernt.",
            ReminderOutcome.PermissionDenied =>
                "Benachrichtigungen sind nicht erlaubt. Bitte in den Android-Einstellungen für Rascio erlauben.",
            _ => "Dafür ist es zu spät: das Ereignis beginnt gleich.",
        };
    }

    private EventItem ToItem(SkyEventDto e)
    {
        // Meteorschauer haben kein genaues Maximum: angezeigt wird die Nacht, ohne Uhrzeit.
        var item = e.Type == "MeteorShower"
            ? new EventItem(e, $"Nacht zum {e.Start.UtcDateTime.ToString("dd.MM.", System.Globalization.CultureInfo.InvariantCulture)}",
                "", TypeLabel(e.Type))
            : new EventItem(e, ScoreText.Day(e.Start, _zone), $"{ScoreText.Time(e.Start, _zone)} Uhr", TypeLabel(e.Type));

        item.HasReminder = _reminders.IsSet(e.Id);
        return item;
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
