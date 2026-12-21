namespace SorrisoEmDia.Domain;

public enum TreatmentKind
{
    ClearAligners,
    FixedBraces,
}

/// <summary>
/// A treatment is a list of reminder plans. The kind only picks the plans it starts with,
/// so a mixed treatment (braces above, aligners below) needs no special case.
/// </summary>
public sealed class Treatment
{
    private readonly List<IReminderPlan> _plans;

    private Treatment(TreatmentKind kind, IEnumerable<IReminderPlan> plans)
    {
        Kind = kind;
        _plans = [.. plans];
    }

    public TreatmentKind Kind { get; }
    public IReadOnlyList<IReminderPlan> Plans => _plans;

    public AlignerChangePlan? Aligners => _plans.OfType<AlignerChangePlan>().FirstOrDefault();

    public AppointmentPlan? Appointments => _plans.OfType<AppointmentPlan>().FirstOrDefault();

    /// <summary>Null until the orthodontist asks for elastics, with aligners or braces alike.</summary>
    public ElasticsPlan? Elastics => _plans.OfType<ElasticsPlan>().FirstOrDefault();

    /// <summary>The earliest date among the plans: what the widget shows.</summary>
    public DateOnly? NextDue => _plans.Min(plan => plan.NextDue);

    public static Treatment ForClearAligners(AlignerChangePlan aligners, AppointmentPlan? appointments = null)
    {
        ArgumentNullException.ThrowIfNull(aligners);
        return new Treatment(TreatmentKind.ClearAligners, appointments is null ? [aligners] : [aligners, appointments]);
    }

    public static Treatment ForFixedBraces(AppointmentPlan appointments)
    {
        ArgumentNullException.ThrowIfNull(appointments);
        return new Treatment(TreatmentKind.FixedBraces, [appointments]);
    }

    public void Add(IReminderPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _plans.Add(plan);
    }

    public void StartElastics(ElasticsPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (Elastics is not null) throw new DomainException(DomainError.InvalidElastics);
        _plans.Add(plan);
    }

    /// <summary>The orthodontist no longer asks for elastics: their count is dropped.</summary>
    public void StopElastics() => _plans.RemoveAll(plan => plan is ElasticsPlan);

    /// <summary>Only the plans the app knows how to save. A new kind of plan must be added here too.</summary>
    public TreatmentSnapshot ToSnapshot()
    {
        if (_plans.Any(plan => plan is not (AlignerChangePlan or AppointmentPlan or ElasticsPlan)))
            throw new NotSupportedException("A plan of this kind cannot be saved yet.");

        return new TreatmentSnapshot(Kind, Aligners?.ToSnapshot(), Appointments?.ToSnapshot(), Elastics?.ToSnapshot());
    }

    public static Treatment Restore(TreatmentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var aligners = snapshot.Aligners is { } a ? AlignerChangePlan.Restore(a) : null;
        var appointments = snapshot.Appointments is { } b ? AppointmentPlan.Restore(b) : null;

        var treatment = snapshot.Kind switch
        {
            TreatmentKind.ClearAligners when aligners is not null => ForClearAligners(aligners, appointments),
            TreatmentKind.FixedBraces when appointments is not null => WithOptional(ForFixedBraces(appointments), aligners),
            _ => throw new DomainException(DomainError.InvalidSnapshot),
        };

        var elastics = snapshot.Elastics is { } e ? ElasticsPlan.Restore(e) : null;
        return WithOptional(treatment, elastics);
    }

    private static Treatment WithOptional(Treatment treatment, IReminderPlan? plan)
    {
        if (plan is not null) treatment.Add(plan);
        return treatment;
    }

    public IReadOnlyList<Alert> AlertsFor(DateOnly today) =>
        [.. _plans.SelectMany(plan => plan.AlertsFor(today)).OrderBy(alert => alert.DueOn)];
}
