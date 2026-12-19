namespace SorrisoEmDia.Domain.Tests;

public class TreatmentTests
{
    private static readonly DateOnly Start = new(2026, 12, 19);

    [Fact]
    public void Aligners_and_visits_live_together_and_the_earliest_comes_first()
    {
        var treatment = Treatment.ForClearAligners(
            new AlignerChangePlan(Start, 14, new Supply(0)),
            new AppointmentPlan(Start.AddDays(-35), 42));

        Assert.Equal(Start.AddDays(7), treatment.NextDue);
        Expect.Kinds([AlertKind.BookAppointment, AlertKind.RestockNeeded], treatment.AlertsFor(Start));
    }

    [Fact]
    public void Braces_never_ask_to_change_an_aligner()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Start, 42));

        var kinds = Enumerable.Range(0, 100).SelectMany(day => treatment.AlertsFor(Start.AddDays(day))).Select(alert => alert.Kind).Distinct();

        Expect.Same([AlertKind.BookAppointment], kinds);
    }

    [Fact]
    public void A_mixed_treatment_only_needs_another_plan()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Start, 42));

        treatment.Add(new AlignerChangePlan(Start, 7, new Supply(3)));

        Assert.Equal(Start.AddDays(7), treatment.NextDue);
    }

    [Fact]
    public void A_finished_plan_no_longer_counts_for_the_next_date()
    {
        var aligners = new AlignerChangePlan(Start, 7, new Supply(0), currentNumber: 2, totalAligners: 2);
        var treatment = Treatment.ForClearAligners(aligners);

        aligners.Complete(Start.AddDays(7));

        Assert.Null(treatment.NextDue);
    }
}
