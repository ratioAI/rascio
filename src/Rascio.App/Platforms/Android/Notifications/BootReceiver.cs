using Android.App;
using Android.Content;
using Rascio.App.Core.Reminders;
using Rascio.App.Services;

namespace Rascio.App.Notifications;

/// <summary>Android loescht alle geplanten Alarme beim Neustart. Danach werden die Erinnerungen neu geplant.</summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action is not (Intent.ActionBootCompleted or Intent.ActionMyPackageReplaced)) return;

        new ReminderService(new PreferencesReminderStore(), new AndroidNotificationScheduler(), TimeProvider.System, TimeZoneInfo.Local)
            .RescheduleAll();
    }
}
