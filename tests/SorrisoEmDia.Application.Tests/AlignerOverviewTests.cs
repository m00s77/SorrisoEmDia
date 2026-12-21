using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application.Tests;

public class AlignerOverviewTests
{
    private static readonly DateOnly Start = new(2026, 12, 19);

    private static AlignerChangePlan Plan(int stock = 3, int number = 1, int? total = null) =>
        new(Start, 14, new Supply(stock), number, total);

    [Theory]
    [InlineData(0, ChangeState.Counting, 14)]
    [InlineData(12, ChangeState.Counting, 2)]
    [InlineData(13, ChangeState.LastDay, 1)]
    [InlineData(14, ChangeState.DueToday, 0)]
    [InlineData(16, ChangeState.Late, -2)]
    public void Tells_where_the_current_aligner_stands(int dayOfWear, ChangeState state, int daysLeft)
    {
        var overview = AlignerOverview.From(Plan(), Start.AddDays(dayOfWear));

        Assert.Equal(state, overview.State);
        Assert.Equal(daysLeft, overview.DaysLeft);
    }

    [Fact]
    public void Without_stock_the_change_cannot_be_confirmed_and_more_are_needed()
    {
        var overview = AlignerOverview.From(Plan(stock: 0), Start);

        Assert.False(overview.CanConfirmChange);
        Assert.True(overview.NeedsRestock);
    }

    [Fact]
    public void The_last_aligner_of_the_treatment_can_be_finished_without_stock()
    {
        var overview = AlignerOverview.From(Plan(stock: 0, number: 20, total: 20), Start);

        Assert.True(overview.CanConfirmChange);
        Assert.True(overview.IsLastOfTreatment);
        Assert.False(overview.NeedsRestock);
    }

    [Fact]
    public void Only_a_change_made_today_can_be_undone()
    {
        var plan = Plan();
        var changedOn = Start.AddDays(14);
        plan.Complete(changedOn);

        Assert.True(AlignerOverview.From(plan, changedOn).CanUndo);
        Assert.False(AlignerOverview.From(plan, changedOn.AddDays(1)).CanUndo);
        Assert.False(AlignerOverview.From(Plan(), Start).CanUndo);
    }

    [Fact]
    public void A_finished_treatment_asks_for_nothing()
    {
        var plan = Plan(stock: 0, number: 2, total: 2);
        plan.Complete(Start.AddDays(14));

        var overview = AlignerOverview.From(plan, Start.AddDays(30));

        Assert.Equal(ChangeState.Finished, overview.State);
        Assert.False(overview.CanConfirmChange);
        Assert.False(overview.NeedsRestock);
    }
}
