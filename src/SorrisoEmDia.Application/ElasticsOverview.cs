using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

/// <summary>What the screens show about the elastics, already worked out for today. Holds no text.</summary>
/// <param name="DaysLeft">Whole days the stock covers. Null while paused until resumed.</param>
/// <param name="PausedUntil">Set while paused until a date.</param>
public sealed record ElasticsOverview(
    int Level,
    int Stock,
    int ChangesPerDay,
    int PerChange,
    int BagSize,
    int? DaysLeft,
    DateOnly? RunsOutOn,
    bool IsPaused,
    DateOnly? PausedUntil,
    bool NeedsRestock)
{
    public int DailyUse => ChangesPerDay * PerChange;

    public static ElasticsOverview From(ElasticsPlan plan, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var paused = plan.IsPausedOn(today);
        return new ElasticsOverview(
            plan.Level,
            plan.StockOn(today),
            plan.ChangesPerDay,
            plan.PerChange,
            plan.BagSize,
            paused ? null : plan.DaysLeft(today),
            paused ? null : plan.RunsOutOn,
            paused,
            paused ? plan.PausedUntil : null,
            plan.NeedsRestock(today));
    }
}
