using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

/// <summary>Which reminders the user wants, and at what time of day. All on by default.</summary>
public sealed record NotificationSettings(bool AlignerChange, bool Stock, bool Appointments, TimeOnly TimeOfDay)
{
    public static NotificationSettings Default { get; } = new(true, true, true, new TimeOnly(9, 0));

    public bool Allows(AlertKind kind) => kind switch
    {
        AlertKind.AlignerLastDay or AlertKind.AlignerChangeDue => AlignerChange,
        AlertKind.RestockNeeded or AlertKind.ElasticsRestockNeeded => Stock,
        AlertKind.BookAppointment or AlertKind.AppointmentTomorrow or AlertKind.AppointmentToday or AlertKind.ConfirmAppointment => Appointments,
        _ => true,
    };
}

/// <summary>Where the choices are kept. They are not personal data, so they live outside the encrypted database.</summary>
public interface INotificationSettingsStore
{
    NotificationSettings Load();

    void Save(NotificationSettings settings);
}

/// <summary>Hands the reminders to the phone, which shows them with the app closed. Each call replaces the previous ones.</summary>
public interface INotificationScheduler
{
    /// <param name="renewAt">When to plan again, before the planned days run out.</param>
    Task ReplaceAllAsync(IReadOnlyList<PlannedNotification> notifications, DateTime renewAt, CancellationToken cancellationToken = default);
}
