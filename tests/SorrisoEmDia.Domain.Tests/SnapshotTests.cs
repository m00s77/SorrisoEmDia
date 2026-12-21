namespace SorrisoEmDia.Domain.Tests;

public class SnapshotTests
{
    private static readonly DateOnly Start = new(2026, 12, 19);

    [Fact]
    public void An_aligner_plan_comes_back_exactly_as_it_was()
    {
        var plan = new AlignerChangePlan(Start, 14, new Supply(3, alertAt: 1), currentNumber: 4, totalAligners: 20);
        plan.Complete(Start.AddDays(15));

        var restored = AlignerChangePlan.Restore(plan.ToSnapshot());

        Assert.Equal(5, restored.CurrentNumber);
        Assert.Equal(20, restored.TotalAligners);
        Assert.Equal(plan.StartedOn, restored.StartedOn);
        Assert.Equal(14, restored.DaysPerAligner);
        Assert.Equal(2, restored.Stock.Quantity);
        Assert.Equal(1, restored.Stock.AlertAt);
        Assert.False(restored.IsFinished);
        Expect.Same(plan.History, restored.History);
    }

    [Fact]
    public void A_restored_plan_keeps_working_and_can_undo()
    {
        var plan = new AlignerChangePlan(Start, 14, new Supply(2));
        plan.Complete(Start.AddDays(14));

        var restored = AlignerChangePlan.Restore(plan.ToSnapshot());
        restored.UndoLastChange();

        Assert.Equal(1, restored.CurrentNumber);
        Assert.Equal(2, restored.Stock.Quantity);
    }

    [Fact]
    public void A_finished_treatment_stays_finished()
    {
        var plan = new AlignerChangePlan(Start, 14, new Supply(0), currentNumber: 5, totalAligners: 5);
        plan.Complete(Start.AddDays(14));

        Assert.True(AlignerChangePlan.Restore(plan.ToSnapshot()).IsFinished);
    }

    [Fact]
    public void Rejects_saved_data_that_breaks_the_rules()
    {
        var valid = new AlignerChangePlan(Start, 14, new Supply(1)).ToSnapshot();

        Expect.Error(DomainError.InvalidDuration, () => AlignerChangePlan.Restore(valid with { DaysPerAligner = 0 }));
        Expect.Error(DomainError.InvalidQuantity, () => AlignerChangePlan.Restore(valid with { Stock = -1 }));
        Expect.Error(DomainError.InvalidSnapshot, () => AlignerChangePlan.Restore(valid with { IsFinished = true }));
    }

    [Fact]
    public void Visits_and_bookings_come_back()
    {
        var plan = new AppointmentPlan(Start, 42, 10);
        plan.Complete(Start.AddDays(40), "Arco novo");
        plan.Book(new DateTime(2027, 3, 10, 9, 30, 0));

        var restored = AppointmentPlan.Restore(plan.ToSnapshot());

        Assert.Equal(plan.BookedFor, restored.BookedFor);
        Assert.Equal(plan.LastVisitOn, restored.LastVisitOn);
        Assert.Equal(10, restored.BookAheadDays);
        Expect.Same(plan.History, restored.History);
    }

    [Fact]
    public void A_treatment_keeps_its_kind_and_plans()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Start, 42));
        treatment.Add(new AlignerChangePlan(Start, 7, new Supply(3)));

        var restored = Treatment.Restore(treatment.ToSnapshot());

        Assert.Equal(TreatmentKind.FixedBraces, restored.Kind);
        Assert.Equal(2, restored.Plans.Count);
        Assert.Equal(Start.AddDays(7), restored.NextDue);
    }

    [Fact]
    public void Aligners_cannot_be_restored_without_their_plan() =>
        Expect.Error(DomainError.InvalidSnapshot, () => Treatment.Restore(new TreatmentSnapshot(TreatmentKind.ClearAligners, null, null)));
}
