using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

public enum AppointmentState
{
    /// <summary>No visit booked and no regular interval to expect one.</summary>
    None,

    /// <summary>Not booked yet, but expected from the interval.</summary>
    Expected,
    Booked,

    /// <summary>The booked day has passed and the visit was not confirmed.</summary>
    Passed,
}

/// <summary>What the main screen shows about the next visit. Holds no text: the screen words it.</summary>
public sealed record AppointmentOverview(
    AppointmentState State,
    DateTime? BookedFor,
    DateOnly? ExpectedOn,
    int? DaysUntil,
    int? IntervalDays,
    bool ShouldBook)
{
    public static AppointmentOverview None { get; } = new(AppointmentState.None, null, null, null, null, false);

    public static AppointmentOverview From(AppointmentPlan? plan, DateOnly today)
    {
        if (plan is null) return None;

        var shouldBook = plan.AlertsFor(today).Any(alert => alert.Kind == AlertKind.BookAppointment);

        if (plan.BookedFor is { } booked)
        {
            var daysUntil = DateOnly.FromDateTime(booked).DayNumber - today.DayNumber;
            var state = daysUntil < 0 ? AppointmentState.Passed : AppointmentState.Booked;
            return new AppointmentOverview(state, booked, plan.ExpectedOn, daysUntil, plan.IntervalDays, shouldBook);
        }

        return plan.ExpectedOn is { } expected
            ? new AppointmentOverview(AppointmentState.Expected, null, expected, expected.DayNumber - today.DayNumber, plan.IntervalDays, shouldBook)
            : None with { IntervalDays = plan.IntervalDays };
    }
}
