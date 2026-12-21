using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

/// <summary>
/// The actions the screens can take. Each one loads the saved treatment, applies one domain rule and saves it.
/// If the rule refuses, nothing is saved, so the screen and the database never disagree.
/// </summary>
public sealed class TreatmentService(ITreatmentRepository repository, TimeProvider clock)
{
    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public Task<Treatment?> LoadAsync(CancellationToken cancellationToken = default) => repository.LoadAsync(cancellationToken);

    public async Task<Treatment> StartAlignersAsync(AlignerSetup setup, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setup);
        EnsureNotInFuture(setup.StartedOn);

        var plan = new AlignerChangePlan(
            setup.StartedOn,
            setup.DaysPerAligner,
            new Supply(setup.Stock, setup.StockAlertAt),
            setup.CurrentNumber,
            setup.TotalAligners);
        var treatment = Treatment.ForClearAligners(plan);

        await repository.SaveAsync(treatment, cancellationToken);
        return treatment;
    }

    public async Task<Treatment> StartBracesAsync(BracesSetup setup, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setup);
        EnsureNotInFuture(setup.LastVisitOn);

        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(setup.LastVisitOn, setup.IntervalDays));

        await repository.SaveAsync(treatment, cancellationToken);
        return treatment;
    }

    /// <summary>Books, or moves, the next visit. An aligner treatment gets its visits on the first booking.</summary>
    public Task<Treatment> BookAppointmentAsync(DateTime when, CancellationToken cancellationToken = default) =>
        UpdateAsync(
            treatment =>
            {
                if (DateOnly.FromDateTime(when) < Today) throw new DomainException(DomainError.DateInPast);
                AppointmentsOf(treatment).Book(when);
            },
            cancellationToken);

    public Task<Treatment> CancelAppointmentAsync(CancellationToken cancellationToken = default) =>
        UpdateAsync(treatment => AppointmentsOf(treatment, create: false).CancelBooking(), cancellationToken);

    /// <summary>The user went to the booked visit. It is counted on its own day, which may be before today.</summary>
    public Task<Treatment> ConfirmAppointmentAsync(CancellationToken cancellationToken = default) =>
        UpdateAsync(
            treatment =>
            {
                var plan = AppointmentsOf(treatment, create: false);
                if (plan.BookedFor is not { } booked) throw new DomainException(DomainError.NoAppointmentBooked);

                var day = DateOnly.FromDateTime(booked);
                plan.Complete(day < Today ? day : Today);
            },
            cancellationToken);

    /// <param name="days">Null when the dentist has no regular interval.</param>
    public Task<Treatment> SetAppointmentIntervalAsync(int? days, CancellationToken cancellationToken = default) =>
        UpdateAsync(treatment => AppointmentsOf(treatment).ChangeInterval(days), cancellationToken);

    public Task<Treatment> ConfirmChangeAsync(CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Complete(Today), cancellationToken);

    public Task<Treatment> UndoChangeAsync(CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.UndoLastChange(), cancellationToken);

    public Task<Treatment> SetStockAsync(int quantity, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Stock.SetQuantity(quantity), cancellationToken);

    /// <summary>Aligners received from the clinic are added to the ones at home.</summary>
    public Task<Treatment> AddStockAsync(int received, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Stock.Add(received), cancellationToken);

    public Task<Treatment> SetStockAlertAsync(int alertAt, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Stock.SetAlertAt(alertAt), cancellationToken);

    public Task<Treatment> SetDaysPerAlignerAsync(int days, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.ChangeDuration(days), cancellationToken);

    public Task<Treatment> SetAlignersUsedAsync(int used, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.CorrectAlignersUsed(used), cancellationToken);

    public Task<Treatment> CorrectStartAsync(DateOnly startedOn, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(
            plan =>
            {
                EnsureNotInFuture(startedOn);
                plan.CorrectStart(startedOn);
            },
            cancellationToken);

    // Elastics: they can join either kind of treatment. Every action counts the stock up to today first.

    /// <summary>The orthodontist asked for elastics. The stock starts at zero, until the first bags are received.</summary>
    public Task<Treatment> StartElasticsAsync(int changesPerDay, int perChange, CancellationToken cancellationToken = default) =>
        UpdateAsync(treatment => treatment.StartElastics(new ElasticsPlan(Today, changesPerDay, perChange)), cancellationToken);

    public Task<Treatment> StopElasticsAsync(CancellationToken cancellationToken = default) =>
        UpdateAsync(treatment => treatment.StopElastics(), cancellationToken);

    public Task<Treatment> ReceiveElasticsAsync(int bags, int perBag, CancellationToken cancellationToken = default) =>
        UpdateElasticsAsync(plan => plan.Receive(Today, bags, perBag), cancellationToken);

    public Task<Treatment> NextElasticsLevelAsync(int bags, int perBag, CancellationToken cancellationToken = default) =>
        UpdateElasticsAsync(plan => plan.NextLevel(Today, bags, perBag), cancellationToken);

    public Task<Treatment> CorrectElasticsStockAsync(int stock, CancellationToken cancellationToken = default) =>
        UpdateElasticsAsync(plan => plan.CorrectStock(Today, stock), cancellationToken);

    public Task<Treatment> SetElasticsPlanAsync(int changesPerDay, int perChange, CancellationToken cancellationToken = default) =>
        UpdateElasticsAsync(plan => plan.ChangePlan(Today, changesPerDay, perChange), cancellationToken);

    /// <param name="until">The day they come back. Null: until resumed by hand.</param>
    public Task<Treatment> PauseElasticsAsync(DateOnly? until, CancellationToken cancellationToken = default) =>
        UpdateElasticsAsync(plan => plan.Pause(Today, until), cancellationToken);

    public Task<Treatment> ResumeElasticsAsync(CancellationToken cancellationToken = default) =>
        UpdateElasticsAsync(plan => plan.Resume(Today), cancellationToken);

    private Task<Treatment> UpdateElasticsAsync(Action<ElasticsPlan> change, CancellationToken cancellationToken) =>
        UpdateAsync(
            treatment => change(treatment.Elastics ?? throw new InvalidOperationException("This treatment has no elastics.")),
            cancellationToken);

    private Task<Treatment> UpdateAlignersAsync(Action<AlignerChangePlan> change, CancellationToken cancellationToken) =>
        UpdateAsync(
            treatment => change(treatment.Aligners ?? throw new InvalidOperationException("This treatment has no aligners.")),
            cancellationToken);

    private async Task<Treatment> UpdateAsync(Action<Treatment> change, CancellationToken cancellationToken)
    {
        var treatment = await repository.LoadAsync(cancellationToken)
            ?? throw new InvalidOperationException("No treatment has been set up.");

        change(treatment);

        await repository.SaveAsync(treatment, cancellationToken);
        return treatment;
    }

    /// <param name="create">Aligner treatments start without visits. Booking or setting an interval adds them, counted from today.</param>
    private AppointmentPlan AppointmentsOf(Treatment treatment, bool create = true)
    {
        if (treatment.Appointments is { } plan) return plan;
        if (!create) throw new DomainException(DomainError.NoAppointmentBooked);

        plan = new AppointmentPlan(Today, intervalDays: null);
        treatment.Add(plan);
        return plan;
    }

    private void EnsureNotInFuture(DateOnly date)
    {
        if (date > Today) throw new DomainException(DomainError.DateInFuture);
    }
}
