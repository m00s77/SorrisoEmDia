using Foundation;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;
using SorrisoEmDia.Mobile.Notifications;
using SorrisoEmDia.Mobile.Services;
using UserNotifications;

namespace SorrisoEmDia.Mobile.Reminders;

/// <summary>
/// Local notifications, planned with the system. iOS keeps at most 64 pending, so the nearest ones go first;
/// the rest are planned the next time the app opens, as iOS cannot wake the app to renew them.
/// </summary>
public sealed class IosNotificationScheduler : INotificationScheduler
{
    private const int MaxPending = 64;

    public async Task ReplaceAllAsync(IReadOnlyList<PlannedNotification> notifications, DateTime renewAt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        var center = UNUserNotificationCenter.Current;
        center.RemoveAllPendingNotificationRequests();

        // Without the user's permission iOS refuses every request. Nothing to plan, and saving the treatment
        // must not fail because of it: the reminders are planned again whenever the app opens.
        var settings = await center.GetNotificationSettingsAsync();
        if (settings.AuthorizationStatus is not (UNAuthorizationStatus.Authorized or UNAuthorizationStatus.Provisional)) return;

        var index = 0;
        foreach (var planned in notifications.OrderBy(planned => planned.At).Take(MaxPending))
        {
            var (title, text) = AlertTexts.For(planned.Alert.Kind, planned.Alert.DueOn);
            var content = new UNMutableNotificationContent
            {
                Title = title,
                Body = text,
                Sound = UNNotificationSound.Default,
                // Grouped by kind, like Android's one-notification-per-kind.
                ThreadIdentifier = planned.Alert.Kind.ToString(),
            };

            var at = planned.At;
            var when = new NSDateComponents { Year = at.Year, Month = at.Month, Day = at.Day, Hour = at.Hour, Minute = at.Minute };
            var trigger = UNCalendarNotificationTrigger.CreateTrigger(when, repeats: false);
            await center.AddNotificationRequestAsync(UNNotificationRequest.FromIdentifier($"reminder-{index++}", content, trigger));
        }
    }
}

public sealed class IosNotificationPermission : INotificationPermission
{
    public async Task<bool> IsAllowedAsync()
    {
        var settings = await UNUserNotificationCenter.Current.GetNotificationSettingsAsync();
        return settings.AuthorizationStatus is UNAuthorizationStatus.Authorized or UNAuthorizationStatus.Provisional;
    }

    public async Task RequestAsync() =>
        await UNUserNotificationCenter.Current.RequestAuthorizationAsync(
            UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound | UNAuthorizationOptions.Badge);
}
