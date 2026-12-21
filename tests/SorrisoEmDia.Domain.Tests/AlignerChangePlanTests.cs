namespace SorrisoEmDia.Domain.Tests;

public class AlignerChangePlanTests
{
    private static readonly DateOnly Start = new(2026, 12, 19);

    private static AlignerChangePlan Plan(int stock = 5, int days = 14, int alertAt = 0, int number = 1, int? total = null) =>
        new(Start, days, new Supply(stock, alertAt), number, total);

    [Fact]
    public void Counts_down_to_the_change_across_the_new_year()
    {
        var plan = Plan();

        Assert.Equal(new DateOnly(2027, 1, 2), plan.ChangeOn);
        Assert.Equal(14, plan.DaysLeft(Start));
        Assert.Equal(-3, plan.DaysLeft(new DateOnly(2027, 1, 5)));
    }

    [Theory]
    [InlineData(12, new AlertKind[0])]
    [InlineData(13, new[] { AlertKind.AlignerLastDay })]
    [InlineData(14, new[] { AlertKind.AlignerChangeDue })]
    [InlineData(20, new[] { AlertKind.AlignerChangeDue })]
    public void Alerts_on_the_last_day_and_until_the_change_is_confirmed(int dayOfWear, AlertKind[] expected) =>
        Expect.Kinds(expected, Plan().AlertsFor(Start.AddDays(dayOfWear)));

    [Fact]
    public void Confirming_a_change_uses_stock_and_restarts_from_the_real_date()
    {
        var plan = Plan(stock: 2);
        var twoDaysLate = Start.AddDays(16);

        plan.Complete(twoDaysLate);

        Assert.Equal(2, plan.CurrentNumber);
        Assert.Equal(1, plan.Stock.Quantity);
        Assert.Equal(twoDaysLate.AddDays(14), plan.ChangeOn);
        Assert.Equal(new WornAligner(1, Start, 14, twoDaysLate), Assert.Single(plan.History));
    }

    [Fact]
    public void Cannot_change_without_stock_and_nothing_is_altered()
    {
        var plan = Plan(stock: 0);

        Expect.Error(DomainError.OutOfStock, () => plan.Complete(Start.AddDays(14)));

        Assert.Equal(1, plan.CurrentNumber);
        Assert.Equal(Start, plan.StartedOn);
        Assert.Empty(plan.History);
    }

    [Fact]
    public void Cannot_change_before_the_current_aligner_started() =>
        Expect.Error(DomainError.DateBeforeStart, () => Plan().Complete(Start.AddDays(-1)));

    [Fact]
    public void Asks_for_more_as_soon_as_the_last_aligner_starts()
    {
        var plan = Plan(stock: 1);
        Assert.Empty(plan.AlertsFor(Start));

        plan.Complete(Start.AddDays(14));

        Expect.Kinds([AlertKind.RestockNeeded], plan.AlertsFor(plan.StartedOn));
    }

    [Fact]
    public void Can_ask_for_more_on_the_second_to_last_aligner() =>
        Expect.Kinds([AlertKind.RestockNeeded], Plan(stock: 1, alertAt: 1).AlertsFor(Start));

    [Theory]
    [InlineData(20, 20, 0, false)] // wearing the last of the treatment
    [InlineData(19, 20, 1, false)] // the last one is at home
    [InlineData(19, 20, 0, true)]
    public void Does_not_ask_for_more_when_the_treatment_is_covered(int number, int total, int stock, bool expected)
    {
        var alerts = Plan(stock: stock, alertAt: 1, number: number, total: total).AlertsFor(Start);

        Assert.Equal(expected, alerts.Any(alert => alert.Kind == AlertKind.RestockNeeded));
    }

    [Fact]
    public void Finishes_after_the_last_aligner_without_needing_stock()
    {
        var plan = Plan(stock: 0, number: 20, total: 20);

        plan.Complete(Start.AddDays(14));

        Assert.True(plan.IsFinished);
        Assert.Null(plan.NextDue);
        Assert.Empty(plan.AlertsFor(Start.AddDays(60)));
        Expect.Error(DomainError.TreatmentFinished, () => plan.Complete(Start.AddDays(28)));
    }

    [Fact]
    public void Undo_brings_back_the_previous_aligner_stock_and_duration()
    {
        var plan = Plan(stock: 2);
        plan.Complete(Start.AddDays(14));
        plan.ChangeDuration(7);

        plan.UndoLastChange();

        Assert.Equal(1, plan.CurrentNumber);
        Assert.Equal(Start, plan.StartedOn);
        Assert.Equal(14, plan.DaysPerAligner);
        Assert.Equal(2, plan.Stock.Quantity);
        Expect.Error(DomainError.NothingToUndo, plan.UndoLastChange);
    }

    [Fact]
    public void Undo_reopens_a_finished_treatment_without_inventing_stock()
    {
        var plan = Plan(stock: 0, number: 3, total: 3);
        plan.Complete(Start.AddDays(14));

        plan.UndoLastChange();

        Assert.False(plan.IsFinished);
        Assert.Equal(3, plan.CurrentNumber);
        Assert.Equal(0, plan.Stock.Quantity);
    }

    [Fact]
    public void A_new_duration_moves_the_current_change()
    {
        var plan = Plan();

        plan.ChangeDuration(7);

        Assert.Equal(Start.AddDays(7), plan.ChangeOn);
    }

    [Fact]
    public void Correcting_the_start_also_corrects_when_the_previous_one_ended()
    {
        var plan = Plan();
        plan.Complete(Start.AddDays(14));

        plan.CorrectStart(Start.AddDays(12));

        Assert.Equal(Start.AddDays(26), plan.ChangeOn);
        Assert.Equal(Start.AddDays(12), plan.History[0].EndedOn);
        Expect.Error(DomainError.DateBeforeStart, () => plan.CorrectStart(Start.AddDays(-1)));
    }

    [Fact]
    public void Rejects_invalid_setup()
    {
        Expect.Error(DomainError.InvalidDuration, () => Plan(days: 0));
        Expect.Error(DomainError.InvalidAlignerNumber, () => Plan(number: 0));
        Expect.Error(DomainError.InvalidAlignerNumber, () => Plan(number: 8, total: 7));
    }

    [Fact]
    public void Setting_the_aligners_used_moves_the_current_number_and_renumbers_the_changes()
    {
        var plan = Plan();
        plan.Complete(Start.AddDays(14));

        plan.CorrectAlignersUsed(9);

        Assert.Equal(10, plan.CurrentNumber);
        Assert.Equal(9, plan.History.Single().Number);
    }

    [Fact]
    public void The_aligners_used_cannot_be_fewer_than_the_changes_recorded()
    {
        var plan = Plan();
        plan.Complete(Start.AddDays(14));
        plan.Complete(Start.AddDays(28));

        var error = Assert.Throws<DomainException>(() => plan.CorrectAlignersUsed(1));

        Assert.Equal(DomainError.FewerThanRecorded, error.Error);
        Assert.Equal(3, plan.CurrentNumber);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(20)]
    public void The_aligners_used_stay_within_the_treatment(int used)
    {
        var plan = Plan(total: 20);

        var error = Assert.Throws<DomainException>(() => plan.CorrectAlignersUsed(used));

        Assert.Equal(DomainError.InvalidAlignerNumber, error.Error);
    }

    [Fact]
    public void The_last_aligner_can_be_reached_by_setting_the_aligners_used()
    {
        var plan = Plan(total: 20);

        plan.CorrectAlignersUsed(19);

        Assert.True(plan.IsLastOfTreatment);
    }
}
