using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

/// <summary>
/// Plans the reminders again from the saved treatment. Run after every change, when the app opens,
/// after the phone restarts and before the planned days run out.
/// </summary>
public sealed class NotificationService(ITreatmentRepository repository, INotificationSettingsStore settings, INotificationScheduler scheduler, TimeProvider clock)
{
    public const int HorizonDays = 30;

    // Plans again well before the last planned day, in case the phone is off for a few days.
    private const int RenewAfterDays = 23;

    public NotificationSettings Settings => settings.Load();

    public async Task<NotificationSettings> ChangeSettingsAsync(NotificationSettings changed, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(changed);
        settings.Save(changed);
        await RescheduleAsync(cancellationToken);
        return changed;
    }

    public async Task RescheduleAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetLocalNow().DateTime;
        var chosen = settings.Load();
        var treatment = await repository.LoadAsync(cancellationToken);

        IReadOnlyList<PlannedNotification> planned = treatment is null
            ? []
            : [.. NotificationPlanner.Plan(treatment, now, chosen.TimeOfDay, HorizonDays).Where(n => chosen.Allows(n.Alert.Kind))];

        var renewAt = DateOnly.FromDateTime(now).AddDays(RenewAfterDays).ToDateTime(chosen.TimeOfDay);
        await scheduler.ReplaceAllAsync(planned, renewAt, cancellationToken);
    }
}
