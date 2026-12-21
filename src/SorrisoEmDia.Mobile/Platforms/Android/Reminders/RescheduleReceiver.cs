using Android.App;
using Android.Content;
using SorrisoEmDia.Application;
using SorrisoEmDia.Mobile.Widget;

namespace SorrisoEmDia.Mobile.Reminders;

/// <summary>
/// Alarms are lost when the phone restarts, and the plan only covers a few weeks.
/// This plans them again after a restart, an update, a change of clock, and before the plan runs out.
/// </summary>
[BroadcastReceiver(Name = "pt.sorrisoemdia.app.RescheduleReceiver", Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged])]
public sealed class RescheduleReceiver : BroadcastReceiver
{
    private const string RenewAction = "pt.sorrisoemdia.app.RENEW_REMINDERS";

    internal static Intent RenewIntent(Context context) => new Intent(context, typeof(RescheduleReceiver)).SetAction(RenewAction);

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;

        ChangeWidget.UpdateAll(context);

        var pending = GoAsync();
        _ = Task.Run(async () =>
        {
            try
            {
                if (IPlatformApplication.Current?.Services.GetService<NotificationService>() is { } notifications)
                    await notifications.RescheduleAsync();
            }
            catch (Exception e)
            {
                // Nothing to show the user here; the app plans again the next time it opens.
                System.Diagnostics.Debug.WriteLine(e);
            }
            finally
            {
                pending?.Finish();
            }
        });
    }
}
