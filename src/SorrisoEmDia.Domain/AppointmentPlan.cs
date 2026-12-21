namespace SorrisoEmDia.Domain;

public sealed record Visit(DateOnly On, string? Notes);

/// <summary>
/// Clinic visits. For fixed braces this is the main cycle: the dentist does the adjustment,
/// so the user is reminded to book and to attend, never to adjust.
/// </summary>
public sealed class AppointmentPlan : IReminderPlan
{
    private readonly List<Visit> _history = [];

    /// <param name="intervalDays">Days between visits, as told by the dentist.</param>
    /// <param name="bookAheadDays">How long before the expected date to remind the user to book.</param>
    public AppointmentPlan(DateOnly lastVisitOn, int intervalDays, int bookAheadDays = 14)
    {
        if (intervalDays is < 1 or > 730 || bookAheadDays < 0 || bookAheadDays > intervalDays)
            throw new DomainException(DomainError.InvalidInterval);

        LastVisitOn = lastVisitOn;
        IntervalDays = intervalDays;
        BookAheadDays = bookAheadDays;
    }

    public DateOnly LastVisitOn { get; private set; }
    public int IntervalDays { get; }
    public int BookAheadDays { get; }

    /// <summary>Local date and time at the clinic. Null while nothing is booked.</summary>
    public DateTime? BookedFor { get; private set; }

    public IReadOnlyList<Visit> History => _history;

    public DateOnly ExpectedOn => LastVisitOn.AddDays(IntervalDays);

    public DateOnly? NextDue => BookedFor is { } booked ? DateOnly.FromDateTime(booked) : ExpectedOn;

    public IEnumerable<Alert> AlertsFor(DateOnly today)
    {
        if (BookedFor is not { } booked)
        {
            var bookFrom = ExpectedOn.AddDays(-BookAheadDays);
            if (today >= bookFrom) yield return new Alert(AlertKind.BookAppointment, ExpectedOn, bookFrom);
            yield break;
        }

        var day = DateOnly.FromDateTime(booked);
        var daysLeft = day.DayNumber - today.DayNumber;
        if (daysLeft == 1) yield return new Alert(AlertKind.AppointmentTomorrow, day, today);
        if (daysLeft == 0) yield return new Alert(AlertKind.AppointmentToday, day, today);
        if (daysLeft < 0) yield return new Alert(AlertKind.ConfirmAppointment, day, day.AddDays(1));
    }

    /// <summary>Books, or moves an existing booking.</summary>
    public void Book(DateTime when)
    {
        if (DateOnly.FromDateTime(when) < LastVisitOn) throw new DomainException(DomainError.DateBeforeStart);
        BookedFor = when;
    }

    public void CancelBooking()
    {
        if (BookedFor is null) throw new DomainException(DomainError.NoAppointmentBooked);
        BookedFor = null;
    }

    public AppointmentSnapshot ToSnapshot() => new(LastVisitOn, IntervalDays, BookAheadDays, BookedFor, [.. _history]);

    public static AppointmentPlan Restore(AppointmentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var plan = new AppointmentPlan(snapshot.LastVisitOn, snapshot.IntervalDays, snapshot.BookAheadDays);
        plan._history.AddRange(snapshot.History ?? []);
        plan.BookedFor = snapshot.BookedFor;
        return plan;
    }

    public void Complete(DateOnly on) => Complete(on, notes: null);

    /// <summary>A visit counts even when it was never booked in the app.</summary>
    public void Complete(DateOnly on, string? notes)
    {
        if (on < LastVisitOn) throw new DomainException(DomainError.DateBeforeStart);

        _history.Add(new Visit(on, string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()));
        LastVisitOn = on;
        BookedFor = null;
    }
}
