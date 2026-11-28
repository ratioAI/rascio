using Android.App;
using Android.Content;
using Rascio.App.Core.Reminders;

namespace Rascio.App.Notifications;

/// <summary>
/// Plant lokale Benachrichtigungen mit dem AlarmManager. Ist "genaue Wecker" erlaubt, kommt die
/// Benachrichtigung minutengenau; sonst plant Android sie mit wenigen Minuten Spielraum.
/// </summary>
public sealed class AndroidNotificationScheduler : INotificationScheduler
{
    public const string ChannelId = "reminders";
    public const string ExtraId = "rascio.reminder.id";
    public const string ExtraTitle = "rascio.reminder.title";
    public const string ExtraBody = "rascio.reminder.body";

    private static Context AppContext => Microsoft.Maui.ApplicationModel.Platform.AppContext;

    public async Task<bool> EnsurePermissionAsync()
    {
        EnsureChannel(AppContext);
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            return true; // Vor Android 13 braucht es keine Laufzeit-Erlaubnis.

        var status = await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var current = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
            return current == PermissionStatus.Granted
                ? current
                : await Permissions.RequestAsync<Permissions.PostNotifications>();
        });
        return status == PermissionStatus.Granted;
    }

    public void Schedule(Reminder reminder)
    {
        var context = AppContext;
        EnsureChannel(context);

        var intent = new Intent(context, typeof(ReminderReceiver));
        intent.PutExtra(ExtraId, reminder.NotificationId);
        intent.PutExtra(ExtraTitle, reminder.Title);
        intent.PutExtra(ExtraBody, reminder.Body);
        var pending = PendingIntent.GetBroadcast(context, reminder.NotificationId, intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        var at = reminder.NotifyAt.ToUnixTimeMilliseconds();

        if (OperatingSystem.IsAndroidVersionAtLeast(31) && !alarms.CanScheduleExactAlarms())
            alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, at, pending);
        else
            alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, at, pending);
    }

    public void Cancel(int notificationId)
    {
        var context = AppContext;
        var intent = new Intent(context, typeof(ReminderReceiver));
        var pending = PendingIntent.GetBroadcast(context, notificationId, intent,
            PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable);

        if (pending is not null)
        {
            ((AlarmManager)context.GetSystemService(Context.AlarmService)!).Cancel(pending);
            pending.Cancel();
        }

        ((NotificationManager)context.GetSystemService(Context.NotificationService)!).Cancel(notificationId);
    }

    public static void EnsureChannel(Context context)
    {
        var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
        if (manager.GetNotificationChannel(ChannelId) is not null) return;

        manager.CreateNotificationChannel(new NotificationChannel(ChannelId, "Erinnerungen", NotificationImportance.Default)
        {
            Description = "Erinnerungen an Himmelsereignisse aus dem Kalender",
        });
    }
}
