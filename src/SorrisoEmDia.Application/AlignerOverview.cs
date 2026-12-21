using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

public enum ChangeState
{
    Counting,
    LastDay,
    DueToday,
    Late,
    Finished,
}

/// <summary>Everything the main screen shows, already worked out. Holds no text: the screen words it.</summary>
public sealed record AlignerOverview(
    ChangeState State,
    int CurrentNumber,
    int? TotalAligners,
    bool IsLastOfTreatment,
    int DaysLeft,
    DateOnly ChangeOn,
    DateOnly StartedOn,
    int DaysPerAligner,
    int Stock,
    int StockAlertAt,
    bool NeedsRestock,
    bool CanConfirmChange,
    bool CanUndo,
    int RecordedChanges)
{
    /// <summary>Aligners worn before the current one, those from before the app included.</summary>
    public int AlignersUsed => CurrentNumber - 1;

    public static AlignerOverview From(AlignerChangePlan plan, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var daysLeft = plan.DaysLeft(today);
        var state = plan.IsFinished
            ? ChangeState.Finished
            : daysLeft switch
            {
                > 1 => ChangeState.Counting,
                1 => ChangeState.LastDay,
                0 => ChangeState.DueToday,
                _ => ChangeState.Late,
            };

        return new AlignerOverview(
            state,
            plan.CurrentNumber,
            plan.TotalAligners,
            plan.IsLastOfTreatment,
            daysLeft,
            plan.ChangeOn,
            plan.StartedOn,
            plan.DaysPerAligner,
            plan.Stock.Quantity,
            plan.Stock.AlertAt,
            NeedsRestock: !plan.IsFinished && plan.Stock.IsLow && plan.NeedsMoreAligners,
            CanConfirmChange: !plan.IsFinished && (plan.Stock.Quantity > 0 || plan.IsLastOfTreatment),
            // Only a change made today can be undone, so an old one is not undone by mistake.
            CanUndo: plan.History.Count > 0 && plan.History[^1].EndedOn == today,
            RecordedChanges: plan.History.Count);
    }
}
