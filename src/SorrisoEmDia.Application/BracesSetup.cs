namespace SorrisoEmDia.Application;

/// <summary>What the user fills in on the first run for fixed braces.</summary>
/// <param name="IntervalDays">Null when the dentist has not set a regular interval.</param>
public sealed record BracesSetup(DateOnly LastVisitOn, int? IntervalDays);
