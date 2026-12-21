using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application.Tests;

/// <summary>Saves a snapshot, like the real database, so changes that were not saved are lost on the next load.</summary>
internal sealed class InMemoryRepository : ITreatmentRepository
{
    private TreatmentSnapshot? _saved;

    public int Saves { get; private set; }

    public Task<Treatment?> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_saved is null ? null : Treatment.Restore(_saved));

    public Task SaveAsync(Treatment treatment, CancellationToken cancellationToken = default)
    {
        _saved = treatment.ToSnapshot();
        Saves++;
        return Task.CompletedTask;
    }
}

internal sealed class FixedClock(DateOnly today) : TimeProvider
{
    public DateOnly Today { get; set; } = today;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(Today.ToDateTime(new TimeOnly(10, 0)), TimeSpan.Zero);
}
