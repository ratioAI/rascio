using Android.App;
using Android.Content;

namespace Rascio.App.Notifications;

/// <summary>Wird vom AlarmManager geweckt und zeigt die Benachrichtigung. Ein Tipp darauf oeffnet die App.</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;

        var id = intent.GetIntExtra(AndroidNotificationScheduler.ExtraId, 1);
        var title = intent.GetStringExtra(AndroidNotificationScheduler.ExtraTitle) ?? "Rascio";
        var body = intent.GetStringExtra(AndroidNotificationScheduler.ExtraBody) ?? "";

        AndroidNotificationScheduler.EnsureChannel(context);

        var open = new Intent(context, typeof(MainActivity));
        open.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        var tap = PendingIntent.GetActivity(context, id, open, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var notification = new Notification.Builder(context, AndroidNotificationScheduler.ChannelId)
            .SetContentTitle(title)
            .SetContentText(body)
            .SetStyle(new Notification.BigTextStyle().BigText(body))
            .SetSmallIcon(Resource.Drawable.notification_icon)
            .SetAutoCancel(true)
            .SetContentIntent(tap)
            .Build();

        ((NotificationManager)context.GetSystemService(Context.NotificationService)!).Notify(id, notification);
    }
}
