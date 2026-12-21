using Android.App;
using Android.Content;
using SorrisoEmDia.Domain;
using SorrisoEmDia.Mobile.Notifications;
using SorrisoEmDia.Mobile.Widget;

namespace SorrisoEmDia.Mobile.Reminders;

/// <summary>Shows one reminder. The alarm carries only the kind and the date: the text is worded here.</summary>
[BroadcastReceiver(Name = "pt.sorrisoemdia.app.ReminderReceiver", Enabled = true, Exported = false)]
public sealed class ReminderReceiver : BroadcastReceiver
{
    private const string Action = "pt.sorrisoemdia.app.REMINDER";
    private const string KindExtra = "kind";
    private const string DueOnExtra = "due-on";
    private const string ChannelId = "reminders";

    internal static Intent Intent(Context context) => new Intent(context, typeof(ReminderReceiver)).SetAction(Action);

    internal static Intent Intent(Context context, AlertKind kind, DateOnly dueOn) =>
        Intent(context).PutExtra(KindExtra, kind.ToString()).PutExtra(DueOnExtra, dueOn.ToString("O"));

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;

        // The days on the widget move on with the reminders too.
        ChangeWidget.UpdateAll(context);

        if (!Enum.TryParse<AlertKind>(intent.GetStringExtra(KindExtra), out var kind)) return;
        if (!DateOnly.TryParseExact(intent.GetStringExtra(DueOnExtra), "O", out var dueOn)) return;

        var (title, text) = AlertTexts.For(kind, dueOn);
        var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
        manager.CreateNotificationChannel(new NotificationChannel(ChannelId, "Lembretes", NotificationImportance.Default)
        {
            Description = "Troca de alinhador, stock e consultas",
        });

        var open = PendingIntent.GetActivity(
            context,
            0,
            new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var notification = new Notification.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetContentTitle(title)
            .SetContentText(text)
            .SetStyle(new Notification.BigTextStyle().BigText(text))
            .SetContentIntent(open)
            .SetAutoCancel(true)
            .Build();

        // One notification per kind: a repeated reminder replaces yesterday's instead of piling up.
        manager.Notify((int)kind, notification);
    }
}
