using Android.Content;
using Android.Provider;
using SorrisoEmDia.Domain;
using SorrisoEmDia.Mobile.Services;
using SorrisoEmDia.Mobile.Widget;

namespace SorrisoEmDia.Mobile;

/// <summary>Opens the calendar's "new event" screen. No calendar permission and no Google account access.</summary>
public sealed class AndroidCalendarLauncher : ICalendarLauncher
{
    public bool TryAdd(DateTime start, TimeSpan duration, string title, string? location)
    {
        var begin = new DateTimeOffset(start, TimeZoneInfo.Local.GetUtcOffset(start)).ToUnixTimeMilliseconds();
        var intent = new Intent(Intent.ActionInsert)
            .SetData(CalendarContract.Events.ContentUri)
            .PutExtra(CalendarContract.ExtraEventBeginTime, begin)
            .PutExtra(CalendarContract.ExtraEventEndTime, begin + (long)duration.TotalMilliseconds)
            .PutExtra(CalendarContract.IEventsColumns.Title, title)
            .AddFlags(ActivityFlags.NewTask);
        if (!string.IsNullOrWhiteSpace(location)) intent.PutExtra(CalendarContract.IEventsColumns.EventLocation, location);

        try
        {
            Platform.AppContext.StartActivity(intent);
            return true;
        }
        catch (ActivityNotFoundException)
        {
            return false;
        }
    }
}

public sealed class AndroidTreatmentWidget : ITreatmentWidget
{
    public bool IsSupported => true;

    public void Publish(Treatment treatment) => ChangeWidget.Publish(Platform.AppContext, treatment.Aligners);

    public bool RequestPin() => ChangeWidget.RequestPin(Platform.AppContext);
}

/// <summary>Android 13 and newer ask the user before an app can show notifications.</summary>
public sealed class AndroidNotificationPermission : INotificationPermission
{
    public async Task<bool> IsAllowedAsync() =>
        await Permissions.CheckStatusAsync<Permissions.PostNotifications>() == PermissionStatus.Granted;

    public async Task RequestAsync() => await Permissions.RequestAsync<Permissions.PostNotifications>();
}
