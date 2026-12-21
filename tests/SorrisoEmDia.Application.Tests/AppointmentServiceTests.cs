using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application.Tests;

public class AppointmentServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);
    private static readonly DateTime NextVisit = new(2027, 1, 12, 15, 30, 0);

    private readonly InMemoryRepository _repository = new();
    private readonly FixedClock _clock = new(Today);
    private readonly TreatmentService _service;

    public AppointmentServiceTests() => _service = new TreatmentService(_repository, _clock);

    private Task StartAligners() =>
        _service.StartAlignersAsync(new AlignerSetup(Today, DaysPerAligner: 14, CurrentNumber: 1, TotalAligners: null, Stock: 3, StockAlertAt: 0));

    [Fact]
    public async Task Braces_start_with_the_visits_only()
    {
        await _service.StartBracesAsync(new BracesSetup(Today.AddDays(-10), IntervalDays: 42));

        var treatment = await _service.LoadAsync();

        Assert.NotNull(treatment);
        Assert.Equal(TreatmentKind.FixedBraces, treatment.Kind);
        Assert.Null(treatment.Aligners);
        Assert.Equal(Today.AddDays(32), treatment.Appointments?.ExpectedOn);
    }

    [Fact]
    public async Task An_aligner_treatment_gets_its_visits_on_the_first_booking()
    {
        await StartAligners();

        await _service.BookAppointmentAsync(NextVisit);

        var overview = AppointmentOverview.From((await _service.LoadAsync())?.Appointments, Today);
        Assert.Equal(AppointmentState.Booked, overview.State);
        Assert.Equal(NextVisit, overview.BookedFor);
        Assert.Equal(22, overview.DaysUntil);
    }

    [Fact]
    public async Task Without_visits_the_overview_has_nothing_to_show()
    {
        await StartAligners();

        Assert.Equal(AppointmentOverview.None, AppointmentOverview.From((await _service.LoadAsync())?.Appointments, Today));
    }

    [Fact]
    public async Task Rejects_a_booking_in_the_past_and_saves_nothing()
    {
        await StartAligners();
        var saves = _repository.Saves;

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.BookAppointmentAsync(new DateTime(2026, 12, 20, 9, 0, 0)));

        Assert.Equal(DomainError.DateInPast, error.Error);
        Assert.Equal(saves, _repository.Saves);
    }

    [Fact]
    public async Task A_passed_visit_is_confirmed_on_its_own_day()
    {
        await _service.StartBracesAsync(new BracesSetup(Today, IntervalDays: 42));
        await _service.BookAppointmentAsync(NextVisit);
        _clock.Today = new DateOnly(2027, 1, 14);

        Assert.Equal(AppointmentState.Passed, AppointmentOverview.From((await _service.LoadAsync())?.Appointments, _clock.Today).State);

        var plan = (await _service.ConfirmAppointmentAsync()).Appointments;

        Assert.NotNull(plan);
        Assert.Equal(new DateOnly(2027, 1, 12), plan.LastVisitOn);
        Assert.Null(plan.BookedFor);
    }

    [Fact]
    public async Task Cannot_cancel_or_confirm_without_a_booking()
    {
        await StartAligners();

        var cancel = await Assert.ThrowsAsync<DomainException>(() => _service.CancelAppointmentAsync());
        var confirm = await Assert.ThrowsAsync<DomainException>(() => _service.ConfirmAppointmentAsync());

        Assert.Equal(DomainError.NoAppointmentBooked, cancel.Error);
        Assert.Equal(DomainError.NoAppointmentBooked, confirm.Error);
    }

    [Fact]
    public async Task The_interval_can_be_set_later_and_removed()
    {
        await StartAligners();

        await _service.SetAppointmentIntervalAsync(28);
        Assert.Equal(Today.AddDays(28), (await _service.LoadAsync())?.Appointments?.ExpectedOn);

        await _service.SetAppointmentIntervalAsync(null);
        Assert.Equal(AppointmentState.None, AppointmentOverview.From((await _service.LoadAsync())?.Appointments, Today).State);
    }
}
