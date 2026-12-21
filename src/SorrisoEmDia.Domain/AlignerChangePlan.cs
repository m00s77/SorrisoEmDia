namespace SorrisoEmDia.Domain;

/// <summary>An aligner that was worn and replaced (or, for the last one, finished).</summary>
public sealed record WornAligner(int Number, DateOnly StartedOn, int Days, DateOnly EndedOn);

/// <summary>Counts the days of the current aligner and the aligners left to continue the treatment.</summary>
public sealed class AlignerChangePlan : IReminderPlan
{
    private readonly List<WornAligner> _history = [];

    /// <param name="currentNumber">Lets the user start in the middle of a treatment.</param>
    /// <param name="totalAligners">Null when the dentist has not said how many there are.</param>
    public AlignerChangePlan(DateOnly startedOn, int daysPerAligner, Supply stock, int currentNumber = 1, int? totalAligners = null)
    {
        ArgumentNullException.ThrowIfNull(stock);
        EnsureValidDays(daysPerAligner);
        if (currentNumber < 1 || totalAligners < currentNumber) throw new DomainException(DomainError.InvalidAlignerNumber);

        StartedOn = startedOn;
        DaysPerAligner = daysPerAligner;
        Stock = stock;
        CurrentNumber = currentNumber;
        TotalAligners = totalAligners;
    }

    public int CurrentNumber { get; private set; }
    public int? TotalAligners { get; }
    public DateOnly StartedOn { get; private set; }
    public int DaysPerAligner { get; private set; }
    public Supply Stock { get; }
    public bool IsFinished { get; private set; }
    public IReadOnlyList<WornAligner> History => _history;

    /// <summary>The day the next aligner goes in. The last day of wear is the day before.</summary>
    public DateOnly ChangeOn => StartedOn.AddDays(DaysPerAligner);

    public DateOnly? NextDue => IsFinished ? null : ChangeOn;

    /// <summary>True when there are not enough aligners at home to reach the end of the treatment.</summary>
    public bool NeedsMoreAligners => TotalAligners is not { } total || CurrentNumber + Stock.Quantity < total;

    /// <summary>True while wearing the last aligner of the treatment, when the total is known.</summary>
    public bool IsLastOfTreatment => CurrentNumber == TotalAligners;

    /// <summary>Negative when the change is late.</summary>
    public int DaysLeft(DateOnly today) => ChangeOn.DayNumber - today.DayNumber;

    public IEnumerable<Alert> AlertsFor(DateOnly today)
    {
        if (IsFinished || today < StartedOn) yield break;

        var daysLeft = DaysLeft(today);
        if (daysLeft == 1) yield return new Alert(AlertKind.AlignerLastDay, ChangeOn, today);
        if (daysLeft <= 0) yield return new Alert(AlertKind.AlignerChangeDue, ChangeOn, ChangeOn);

        // The app already shows this at the moment of the change, so the notification waits for the next day.
        if (Stock.IsLow && NeedsMoreAligners) yield return new Alert(AlertKind.RestockNeeded, ChangeOn, StartedOn.AddDays(1));
    }

    /// <summary>Early and late changes are both allowed: the next period counts from the real date.</summary>
    public void Complete(DateOnly on)
    {
        EnsureNotFinished();
        if (on < StartedOn) throw new DomainException(DomainError.DateBeforeStart);

        if (!IsLastOfTreatment) Stock.TakeOne();
        _history.Add(new WornAligner(CurrentNumber, StartedOn, DaysPerAligner, on));

        if (IsLastOfTreatment)
        {
            IsFinished = true;
            return;
        }

        CurrentNumber++;
        StartedOn = on;
    }

    public void UndoLastChange()
    {
        if (_history.Count == 0) throw new DomainException(DomainError.NothingToUndo);

        var previous = _history[^1];
        _history.RemoveAt(_history.Count - 1);

        if (IsFinished) IsFinished = false;
        else Stock.Add(1);

        CurrentNumber = previous.Number;
        StartedOn = previous.StartedOn;
        DaysPerAligner = previous.Days;
    }

    /// <summary>Applies to the current aligner and the next ones. Past aligners keep their own duration.</summary>
    public void ChangeDuration(int days)
    {
        EnsureNotFinished();
        EnsureValidDays(days);
        DaysPerAligner = days;
    }

    /// <summary>
    /// Sets how many aligners were worn before the current one, for someone who installed the app in the middle
    /// of the treatment. The changes recorded in the app are numbered again to follow on from it.
    /// </summary>
    public void CorrectAlignersUsed(int used)
    {
        EnsureNotFinished();
        if (used < 0 || used + 1 > TotalAligners) throw new DomainException(DomainError.InvalidAlignerNumber);
        if (used < _history.Count) throw new DomainException(DomainError.FewerThanRecorded);

        var shift = used + 1 - CurrentNumber;
        for (var i = 0; i < _history.Count; i++) _history[i] = _history[i] with { Number = _history[i].Number + shift };
        CurrentNumber = used + 1;
    }

    public void CorrectStart(DateOnly startedOn)
    {
        EnsureNotFinished();
        if (_history.Count > 0 && startedOn < _history[^1].StartedOn) throw new DomainException(DomainError.DateBeforeStart);
        if (_history.Count > 0) _history[^1] = _history[^1] with { EndedOn = startedOn };
        StartedOn = startedOn;
    }

    public AlignerChangeSnapshot ToSnapshot() =>
        new(CurrentNumber, TotalAligners, StartedOn, DaysPerAligner, Stock.Quantity, Stock.AlertAt, IsFinished, [.. _history]);

    /// <summary>Rebuilds a plan saved with <see cref="ToSnapshot"/>, checking the same rules as the constructor.</summary>
    public static AlignerChangePlan Restore(AlignerChangeSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsFinished && snapshot.CurrentNumber != snapshot.TotalAligners) throw new DomainException(DomainError.InvalidSnapshot);

        var plan = new AlignerChangePlan(
            snapshot.StartedOn,
            snapshot.DaysPerAligner,
            new Supply(snapshot.Stock, snapshot.StockAlertAt),
            snapshot.CurrentNumber,
            snapshot.TotalAligners);
        plan._history.AddRange(snapshot.History ?? []);
        plan.IsFinished = snapshot.IsFinished;
        return plan;
    }

    private void EnsureNotFinished()
    {
        if (IsFinished) throw new DomainException(DomainError.TreatmentFinished);
    }

    private static void EnsureValidDays(int days)
    {
        if (days is < 1 or > 365) throw new DomainException(DomainError.InvalidDuration);
    }
}
