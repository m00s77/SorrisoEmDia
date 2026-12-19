namespace SorrisoEmDia.Domain;

public sealed record PlannedNotification(DateTime At, Alert Alert);

/// <summary>
/// Turns a treatment into the local notifications to hand to the phone, which then fire with the app closed.
/// Run it again after every change, and after the phone restarts.
/// </summary>
public static class NotificationPlanner
{
    /// <param name="now">Local time. Nothing is planned at or before it.</param>
    /// <param name="timeOfDay">The hour the user chose for reminders.</param>
    public static IReadOnlyList<PlannedNotification> Plan(Treatment treatment, DateTime now, TimeOnly timeOfDay, int horizonDays = 30)
    {
        ArgumentNullException.ThrowIfNull(treatment);
        if (horizonDays < 1) throw new DomainException(DomainError.InvalidHorizon);

        var today = DateOnly.FromDateTime(now);
        var planned = new List<PlannedNotification>();

        for (var offset = 0; offset < horizonDays; offset++)
        {
            var day = today.AddDays(offset);
            var at = day.ToDateTime(timeOfDay);
            if (at <= now) continue;

            foreach (var alert in treatment.AlertsFor(day))
            {
                if (IsReminderDay(alert, day)) planned.Add(new PlannedNotification(at, alert));
            }
        }

        return planned;
    }

    // Depends only on dates, never on what was sent before, so planning again cannot repeat a reminder.
    private static bool IsReminderDay(Alert alert, DateOnly day)
    {
        var elapsed = day.DayNumber - alert.FirstReminderOn.DayNumber;
        return elapsed >= 0 && elapsed % RepeatEveryDays(alert.Kind) == 0;
    }

    // A late change is repeated every day until the user confirms it. The rest, once a week, or it is only noise.
    private static int RepeatEveryDays(AlertKind kind) => kind is AlertKind.AlignerChangeDue ? 1 : 7;
}
