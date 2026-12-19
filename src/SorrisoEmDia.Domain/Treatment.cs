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

    public IReadOnlyList<Alert> AlertsFor(DateOnly today) =>
        [.. _plans.SelectMany(plan => plan.AlertsFor(today)).OrderBy(alert => alert.DueOn)];
}
