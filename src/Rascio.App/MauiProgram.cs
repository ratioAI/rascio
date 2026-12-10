using Rascio.App.Core.Api;
using Rascio.App.Core.Places;
using Rascio.App.Core.Reminders;
using Rascio.App.Core.ViewModels;
using Rascio.App.Pages;
using Rascio.App.Services;

namespace Rascio.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Plattformdienste
        builder.Services.AddSingleton<IAppSettings, PreferencesSettings>();
        builder.Services.AddSingleton<IPlaceRepository, PreferencesPlaceRepository>();
        builder.Services.AddSingleton<ILocationService, MauiLocationService>();
        builder.Services.AddSingleton(TimeZoneInfo.Local);
        builder.Services.AddSingleton(TimeProvider.System);

        // Erinnerungen: lokal auf dem Geraet geplant
        builder.Services.AddSingleton<IReminderStore, PreferencesReminderStore>();
#if ANDROID
        builder.Services.AddSingleton<INotificationScheduler, Notifications.AndroidNotificationScheduler>();
#endif
        builder.Services.AddSingleton<ReminderService>();

        // API
        // Der Server schlaeft ohne Anfragen ein. Die erste Anfrage weckt ihn und kann knapp eine Minute dauern.
        builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(75) });
        builder.Services.AddSingleton<IRascioApi, RascioApiClient>();
        builder.Services.AddSingleton<LocationResolver>();

        // ViewModels und Seiten
        builder.Services.AddTransient<TonightViewModel>();
        builder.Services.AddTransient<WeekViewModel>();
        builder.Services.AddTransient<CalendarViewModel>();
        builder.Services.AddTransient<PlacesViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<TonightPage>();
        builder.Services.AddTransient<WeekPage>();
        builder.Services.AddTransient<CalendarPage>();
        builder.Services.AddTransient<PlacesPage>();
        builder.Services.AddTransient<SettingsPage>();

        return builder.Build();
    }
}
