using Android.App;
using Android.Content;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.Reminders;

/// <summary>
/// Local notifications only: AlarmManager wakes <see cref="ReminderReceiver"/>, which shows the notification.
/// No Google services, so it also works on Huawei. Inexact alarms: a reminder may come a few minutes late,
/// but the app needs no permission for exact alarms.
/// </summary>
public sealed class AndroidNotificationScheduler : INotificationScheduler
{
    private const string Shared = "notifications";
    private const string CountKey = "scheduled-count";
    private const int RenewRequestCode = 100_000;

    public Task ReplaceAllAsync(IReadOnlyList<PlannedNotification> notifications, DateTime renewAt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        var context = Platform.AppContext;
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;

        // Intents match by class and action, not by extras, so the same request code finds the old alarm.
        var previous = Preferences.Default.Get(CountKey, 0, Shared);
        for (var code = 0; code < previous; code++)
        {
            if (PendingIntent.GetBroadcast(context, code, ReminderReceiver.Intent(context), PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable) is { } old)
            {
                alarms.Cancel(old);
                old.Cancel();
            }
        }

        for (var code = 0; code < notifications.Count; code++)
        {
            var alert = notifications[code].Alert;
            var intent = ReminderReceiver.Intent(context, alert.Kind, alert.DueOn);
            var pending = PendingIntent.GetBroadcast(context, code, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
            alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, Millis(notifications[code].At), pending);
        }

        Preferences.Default.Set(CountKey, notifications.Count, Shared);

        var renew = PendingIntent.GetBroadcast(context, RenewRequestCode, RescheduleReceiver.RenewIntent(context), PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
        alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, Millis(renewAt), renew);

        return Task.CompletedTask;
    }

    private static long Millis(DateTime local) =>
        new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZoneInfo.Local.GetUtcOffset(local)).ToUnixTimeMilliseconds();
}
