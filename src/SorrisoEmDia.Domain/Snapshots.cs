namespace SorrisoEmDia.Domain;

// Plain data used to save and rebuild the domain. They hold no rules: Restore checks them.

public sealed record AlignerChangeSnapshot(
    int CurrentNumber,
    int? TotalAligners,
    DateOnly StartedOn,
    int DaysPerAligner,
    int Stock,
    int StockAlertAt,
    bool IsFinished,
    IReadOnlyList<WornAligner> History);

public sealed record AppointmentSnapshot(
    DateOnly LastVisitOn,
    int? IntervalDays,
    int BookAheadDays,
    DateTime? BookedFor,
    IReadOnlyList<Visit> History);

public sealed record ElasticsSnapshot(
    int Level,
    int ChangesPerDay,
    int PerChange,
    int BagSize,
    DateOnly CountedOn,
    int Stock,
    bool IsPaused,
    DateOnly? PausedUntil);

/// <param name="Elastics">Added later: treatments saved before have none.</param>
public sealed record TreatmentSnapshot(
    TreatmentKind Kind,
    AlignerChangeSnapshot? Aligners,
    AppointmentSnapshot? Appointments,
    ElasticsSnapshot? Elastics = null);
