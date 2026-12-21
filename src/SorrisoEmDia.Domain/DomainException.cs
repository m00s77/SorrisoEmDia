namespace SorrisoEmDia.Domain;

/// <summary>A business rule was broken. <see cref="Error"/> lets the UI show a translated message.</summary>
public sealed class DomainException(DomainError error) : Exception(error.ToString())
{
    public DomainError Error { get; } = error;
}

public enum DomainError
{
    InvalidDuration,
    InvalidQuantity,
    InvalidAlignerNumber,
    InvalidInterval,
    DateBeforeStart,
    OutOfStock,
    TreatmentFinished,
    NothingToUndo,
    NoAppointmentBooked,
    InvalidHorizon,
    DateInFuture,
    DateInPast,
    InvalidSnapshot,
    FewerThanRecorded,
    DocumentEmpty,
    DocumentTooLarge,
    InvalidElastics,
}
