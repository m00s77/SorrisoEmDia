namespace SorrisoEmDia.Application;

/// <summary>What the user fills in on the first run.</summary>
/// <param name="StockAlertAt">0: warn on the last aligner. 1: on the second to last.</param>
public sealed record AlignerSetup(
    DateOnly StartedOn,
    int DaysPerAligner,
    int CurrentNumber,
    int? TotalAligners,
    int Stock,
    int StockAlertAt);
