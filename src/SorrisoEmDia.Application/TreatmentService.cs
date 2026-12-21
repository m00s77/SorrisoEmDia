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

    public Task<Treatment> ConfirmChangeAsync(CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Complete(Today), cancellationToken);

    public Task<Treatment> UndoChangeAsync(CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.UndoLastChange(), cancellationToken);

    public Task<Treatment> SetStockAsync(int quantity, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Stock.SetQuantity(quantity), cancellationToken);

    public Task<Treatment> SetStockAlertAsync(int alertAt, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.Stock.SetAlertAt(alertAt), cancellationToken);

    public Task<Treatment> SetDaysPerAlignerAsync(int days, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(plan => plan.ChangeDuration(days), cancellationToken);

    public Task<Treatment> CorrectStartAsync(DateOnly startedOn, CancellationToken cancellationToken = default) =>
        UpdateAlignersAsync(
            plan =>
            {
                EnsureNotInFuture(startedOn);
                plan.CorrectStart(startedOn);
            },
            cancellationToken);

    private async Task<Treatment> UpdateAlignersAsync(Action<AlignerChangePlan> change, CancellationToken cancellationToken)
    {
        var treatment = await repository.LoadAsync(cancellationToken)
            ?? throw new InvalidOperationException("No treatment has been set up.");
        var plan = treatment.Aligners
            ?? throw new InvalidOperationException("This treatment has no aligners.");

        change(plan);

        await repository.SaveAsync(treatment, cancellationToken);
        return treatment;
    }

    private void EnsureNotInFuture(DateOnly date)
    {
        if (date > Today) throw new DomainException(DomainError.DateInFuture);
    }
}
