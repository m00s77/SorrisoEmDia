using SorrisoEmDia.Application;

namespace SorrisoEmDia.Mobile.Services;

/// <summary>The reminder choices are not personal data, so the app's plain preferences are enough.</summary>
public sealed class PreferencesNotificationSettingsStore(IPreferences preferences) : INotificationSettingsStore
{
    private const string Shared = "notifications";

    public NotificationSettings Load()
    {
        var defaults = NotificationSettings.Default;
        var minutes = preferences.Get("time-minutes", defaults.TimeOfDay.Hour * 60 + defaults.TimeOfDay.Minute, Shared);

        return new NotificationSettings(
            preferences.Get("aligner-change", defaults.AlignerChange, Shared),
            preferences.Get("stock", defaults.Stock, Shared),
            preferences.Get("appointments", defaults.Appointments, Shared),
            TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(Math.Clamp(minutes, 0, 24 * 60 - 1))));
    }

    public void Save(NotificationSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        preferences.Set("aligner-change", settings.AlignerChange, Shared);
        preferences.Set("stock", settings.Stock, Shared);
        preferences.Set("appointments", settings.Appointments, Shared);
        preferences.Set("time-minutes", settings.TimeOfDay.Hour * 60 + settings.TimeOfDay.Minute, Shared);
    }
}
