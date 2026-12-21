namespace SorrisoEmDia.Domain.Tests;

public class AppointmentPlanTests
{
    private static readonly DateOnly LastVisit = new(2026, 12, 1);
    private static readonly DateTime Booking = new(2027, 1, 12, 15, 30, 0);
    private static readonly DateOnly BookingDay = new(2027, 1, 12);

    private static AppointmentPlan EverySixWeeks() => new(LastVisit, intervalDays: 42, bookAheadDays: 14);

    [Fact]
    public void Reminds_to_book_two_weeks_ahead_until_something_is_booked()
    {
        var plan = EverySixWeeks();

        Assert.Equal(BookingDay, plan.ExpectedOn);
        Assert.Empty(plan.AlertsFor(new DateOnly(2026, 12, 28)));
        Expect.Kinds([AlertKind.BookAppointment], plan.AlertsFor(new DateOnly(2026, 12, 29)));

        plan.Book(Booking);

        Assert.Empty(plan.AlertsFor(new DateOnly(2026, 12, 29)));
    }

    [Theory]
    [InlineData(-2, new AlertKind[0])]
    [InlineData(-1, new[] { AlertKind.AppointmentTomorrow })]
    [InlineData(0, new[] { AlertKind.AppointmentToday })]
    [InlineData(1, new[] { AlertKind.ConfirmAppointment })]
    public void Follows_a_booked_visit(int daysFromVisit, AlertKind[] expected)
    {
        var plan = EverySixWeeks();
        plan.Book(Booking);

        Expect.Kinds(expected, plan.AlertsFor(BookingDay.AddDays(daysFromVisit)));
    }

    [Fact]
    public void A_visit_starts_the_next_cycle()
    {
        var plan = EverySixWeeks();
        plan.Book(Booking);

        plan.Complete(BookingDay, "  Arco novo  ");

        Assert.Null(plan.BookedFor);
        Assert.Equal(BookingDay.AddDays(42), plan.NextDue);
        Assert.Equal(new Visit(BookingDay, "Arco novo"), Assert.Single(plan.History));
    }

    [Fact]
    public void Booking_again_moves_the_visit_and_cancelling_goes_back_to_the_expected_date()
    {
        var plan = EverySixWeeks();
        plan.Book(Booking);

        plan.Book(Booking.AddDays(3));
        Assert.Equal(BookingDay.AddDays(3), plan.NextDue);

        plan.CancelBooking();
        Assert.Equal(plan.ExpectedOn, plan.NextDue);
        Expect.Error(DomainError.NoAppointmentBooked, plan.CancelBooking);
    }

    [Fact]
    public void Rejects_dates_before_the_last_visit_and_invalid_intervals()
    {
        var plan = EverySixWeeks();

        Expect.Error(DomainError.DateBeforeStart, () => plan.Complete(LastVisit.AddDays(-1)));
        Expect.Error(DomainError.DateBeforeStart, () => plan.Book(new DateTime(2026, 11, 30, 10, 0, 0)));
        Expect.Error(DomainError.InvalidInterval, () => new AppointmentPlan(LastVisit, 0));
        Expect.Error(DomainError.InvalidInterval, () => new AppointmentPlan(LastVisit, 7, bookAheadDays: 8));
    }

    [Fact]
    public void Without_a_regular_interval_only_booked_visits_are_followed()
    {
        var plan = new AppointmentPlan(LastVisit, intervalDays: null);

        Assert.Null(plan.ExpectedOn);
        Assert.Null(plan.NextDue);
        Assert.Empty(plan.AlertsFor(LastVisit.AddDays(400)));

        plan.Book(Booking);

        Assert.Equal(BookingDay, plan.NextDue);
        Expect.Kinds([AlertKind.AppointmentTomorrow], plan.AlertsFor(BookingDay.AddDays(-1)));

        plan.Complete(BookingDay);

        Assert.Null(plan.NextDue);
    }

    [Fact]
    public void The_interval_can_be_changed_or_removed()
    {
        var plan = EverySixWeeks();

        plan.ChangeInterval(28);
        Assert.Equal(LastVisit.AddDays(28), plan.ExpectedOn);

        plan.ChangeInterval(null);
        Assert.Null(plan.ExpectedOn);

        Expect.Error(DomainError.InvalidInterval, () => plan.ChangeInterval(7));
        Expect.Error(DomainError.InvalidInterval, () => plan.ChangeInterval(731));
    }
}
