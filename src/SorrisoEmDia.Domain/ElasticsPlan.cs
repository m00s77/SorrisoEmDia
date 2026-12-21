namespace SorrisoEmDia.Domain;

/// <summary>
/// Elastics worn between the upper and lower teeth, changed several times a day. The stock goes down by itself,
/// following the orthodontist's plan: it is counted on one day, and every later day takes one day's use.
/// Each change (received, corrected, paused…) closes the count on that day and starts again from it.
/// </summary>
public sealed class ElasticsPlan : IReminderPlan
{
    public const int MostChangesPerDay = 12;
    public const int MostPerChange = 6;
    public const int MostBags = 9;
    public const int MostPerBag = 200;
    public const int MostInStock = 9999;

    /// <summary>The stock alert starts when what is left lasts this many days or fewer.</summary>
    public const int WarnDaysAhead = 7;

    public ElasticsPlan(DateOnly countedOn, int changesPerDay, int perChange, int stock = 0, int level = 1, int bagSize = 100)
    {
        EnsureValidPlan(changesPerDay, perChange);
        EnsureValidStock(stock);
        if (level < 1) throw new DomainException(DomainError.InvalidElastics);
        if (bagSize is < 1 or > MostPerBag) throw new DomainException(DomainError.InvalidElastics);

        CountedOn = countedOn;
        ChangesPerDay = changesPerDay;
        PerChange = perChange;
        CountedStock = stock;
        Level = level;
        BagSize = bagSize;
    }

    /// <summary>Goes up each time the orthodontist changes the force: Nível 1, Nível 2…</summary>
    public int Level { get; private set; }

    public int ChangesPerDay { get; private set; }

    /// <summary>Usually 2: one on each side.</summary>
    public int PerChange { get; private set; }

    /// <summary>The last number of elastics in a bag, offered again next time.</summary>
    public int BagSize { get; private set; }

    /// <summary>The day the stock was last counted, and how many there were then.</summary>
    public DateOnly CountedOn { get; private set; }

    public int CountedStock { get; private set; }

    public bool IsPaused { get; private set; }

    /// <summary>The day the elastics come back. Null: until the user resumes.</summary>
    public DateOnly? PausedUntil { get; private set; }

    public int DailyUse => ChangesPerDay * PerChange;

    public bool IsPausedOn(DateOnly day) => IsPaused && (PausedUntil is not { } until || day < until);

    /// <summary>Elastics at home at the start of <paramref name="day"/>.</summary>
    public int StockOn(DateOnly day)
    {
        if (UseStartsOn is not { } start || day <= start) return CountedStock;
        var used = (long)DailyUse * (day.DayNumber - start.DayNumber);
        return (int)Math.Max(0, CountedStock - used);
    }

    /// <summary>The first day there are not enough for a whole day. Null while paused until resumed.</summary>
    public DateOnly? RunsOutOn => UseStartsOn is { } start ? start.AddDays(CountedStock / DailyUse) : null;

    /// <summary>Whole days the stock still covers, counting <paramref name="today"/>. Null while paused until resumed.</summary>
    public int? DaysLeft(DateOnly today) =>
        RunsOutOn is { } runsOut ? Math.Max(0, runsOut.DayNumber - Math.Max(today.DayNumber, UseStartsOn!.Value.DayNumber)) : null;

    public bool NeedsRestock(DateOnly today) => !IsPausedOn(today) && LowFrom is { } low && today >= low;

    public DateOnly? NextDue => IsPaused && PausedUntil is { } until ? until : RunsOutOn;

    public IEnumerable<Alert> AlertsFor(DateOnly today)
    {
        if (today < CountedOn) yield break;

        if (IsPaused && PausedUntil == today) yield return new Alert(AlertKind.ElasticsResume, today, today);

        // Counted from the day it became low, or from the last count when it already was.
        if (NeedsRestock(today) && RunsOutOn is { } runsOut && LowFrom is { } low)
        {
            var first = low > CountedOn ? low : CountedOn;
            yield return new Alert(AlertKind.ElasticsRestockNeeded, runsOut, first);
        }
    }

    /// <summary>Elastics are counted, not completed: use the other actions.</summary>
    public void Complete(DateOnly on) => throw new NotSupportedException("Elastics have no occurrence to complete.");

    /// <summary>Bags received from the clinic, added to the ones at home.</summary>
    public void Receive(DateOnly today, int bags, int perBag)
    {
        var received = Received(bags, perBag);
        CloseCount(today);
        EnsureValidStock(CountedStock + received);
        CountedStock += received;
        BagSize = perBag;
    }

    /// <summary>The orthodontist changed the force: the old elastics no longer serve, the new bags are the stock.</summary>
    public void NextLevel(DateOnly today, int bags, int perBag)
    {
        var received = Received(bags, perBag);
        CloseCount(today);
        Level++;
        CountedStock = received;
        BagSize = perBag;
    }

    /// <summary>Sets the number really at home: elastics break and get lost.</summary>
    public void CorrectStock(DateOnly today, int stock)
    {
        EnsureValidStock(stock);
        CloseCount(today);
        CountedStock = stock;
    }

    public void ChangePlan(DateOnly today, int changesPerDay, int perChange)
    {
        EnsureValidPlan(changesPerDay, perChange);
        CloseCount(today);
        ChangesPerDay = changesPerDay;
        PerChange = perChange;
    }

    /// <param name="until">The day they come back, after today. Null: until the user resumes.</param>
    public void Pause(DateOnly today, DateOnly? until)
    {
        if (until <= today) throw new DomainException(DomainError.DateInPast);
        CloseCount(today);
        IsPaused = true;
        PausedUntil = until;
    }

    public void Resume(DateOnly today)
    {
        CloseCount(today);
        IsPaused = false;
        PausedUntil = null;
    }

    public ElasticsSnapshot ToSnapshot() =>
        new(Level, ChangesPerDay, PerChange, BagSize, CountedOn, CountedStock, IsPaused, PausedUntil);

    public static ElasticsPlan Restore(ElasticsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!snapshot.IsPaused && snapshot.PausedUntil is not null) throw new DomainException(DomainError.InvalidSnapshot);

        return new ElasticsPlan(snapshot.CountedOn, snapshot.ChangesPerDay, snapshot.PerChange, snapshot.Stock, snapshot.Level, snapshot.BagSize)
        {
            IsPaused = snapshot.IsPaused,
            PausedUntil = snapshot.PausedUntil,
        };
    }

    /// <summary>The day the elastics are used from: the count, or the end of the pause. Null while paused until resumed.</summary>
    private DateOnly? UseStartsOn => IsPaused ? PausedUntil : CountedOn;

    private DateOnly? LowFrom => RunsOutOn?.AddDays(-WarnDaysAhead);

    /// <summary>Keeps what was used up to today, and ends a pause whose day has come.</summary>
    private void CloseCount(DateOnly today)
    {
        if (today <= CountedOn) return;

        CountedStock = StockOn(today);
        CountedOn = today;
        if (IsPaused && PausedUntil <= today)
        {
            IsPaused = false;
            PausedUntil = null;
        }
    }

    private static int Received(int bags, int perBag)
    {
        if (bags is < 1 or > MostBags || perBag is < 1 or > MostPerBag) throw new DomainException(DomainError.InvalidElastics);
        return bags * perBag;
    }

    private static void EnsureValidPlan(int changesPerDay, int perChange)
    {
        if (changesPerDay is < 1 or > MostChangesPerDay || perChange is < 1 or > MostPerChange)
            throw new DomainException(DomainError.InvalidElastics);
    }

    private static void EnsureValidStock(int stock)
    {
        if (stock is < 0 or > MostInStock) throw new DomainException(DomainError.InvalidQuantity);
    }
}
