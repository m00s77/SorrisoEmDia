namespace SorrisoEmDia.Domain;

/// <summary>
/// One recurring thing in a treatment (changing an aligner, visiting the clinic).
/// New kinds of reminder are new implementations; existing ones stay untouched.
/// </summary>
public interface IReminderPlan
{
    /// <summary>The next relevant date, or null when the plan is over.</summary>
    DateOnly? NextDue { get; }

    /// <summary>Alerts to show on <paramref name="today"/>. Has no side effects, so it can be asked about future days.</summary>
    IEnumerable<Alert> AlertsFor(DateOnly today);

    /// <summary>Marks the current occurrence as done and moves on to the next one.</summary>
    void Complete(DateOnly on);
}
