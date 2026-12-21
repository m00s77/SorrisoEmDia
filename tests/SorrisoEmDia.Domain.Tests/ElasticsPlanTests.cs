namespace SorrisoEmDia.Domain.Tests;

public class ElasticsPlanTests
{
    private static readonly DateOnly Day = new(2027, 1, 4);

    // 4 changes of 2 elastics: 8 a day.
    private static ElasticsPlan Plan(int stock = 100) => new(Day, changesPerDay: 4, perChange: 2, stock: stock);

    [Fact]
    public void The_stock_goes_down_by_one_day_of_use_per_day()
    {
        var plan = Plan();

        Assert.Equal(100, plan.StockOn(Day));
        Assert.Equal(92, plan.StockOn(Day.AddDays(1)));
        Assert.Equal(20, plan.StockOn(Day.AddDays(10)));
        Assert.Equal(0, plan.StockOn(Day.AddDays(30)));
    }

    [Fact]
    public void It_runs_out_on_the_first_day_without_enough_for_the_whole_day()
    {
        var plan = Plan(100);

        // 100 / 8 = 12 whole days.
        Assert.Equal(Day.AddDays(12), plan.RunsOutOn);
        Assert.Equal(12, plan.DaysLeft(Day));
        Assert.Equal(2, plan.DaysLeft(Day.AddDays(10)));
        Assert.Equal(0, plan.DaysLeft(Day.AddDays(20)));
    }

    [Fact]
    public void The_stock_alert_starts_a_week_before_it_runs_out()
    {
        var plan = Plan(100);

        Assert.Empty(plan.AlertsFor(Day.AddDays(4)));
        var alert = Assert.Single(plan.AlertsFor(Day.AddDays(5)));
        Assert.Equal(AlertKind.ElasticsRestockNeeded, alert.Kind);
        Assert.Equal(Day.AddDays(12), alert.DueOn);
        Assert.Equal(Day.AddDays(5), alert.FirstReminderOn);
    }

    [Fact]
    public void With_no_elastics_at_home_the_alert_is_at_once()
    {
        var alert = Assert.Single(Plan(0).AlertsFor(Day));
        Assert.Equal(AlertKind.ElasticsRestockNeeded, alert.Kind);
        Assert.Equal(Day, alert.FirstReminderOn);
    }

    [Fact]
    public void Received_bags_are_added_to_what_is_left_today()
    {
        var plan = Plan(100);

        plan.Receive(Day.AddDays(10), bags: 2, perBag: 50);

        Assert.Equal(120, plan.StockOn(Day.AddDays(10)));
        Assert.Equal(112, plan.StockOn(Day.AddDays(11)));
        Assert.Equal(50, plan.BagSize);
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(10, 50)]
    [InlineData(1, 0)]
    [InlineData(1, 201)]
    public void Bags_must_be_one_to_nine_with_one_to_two_hundred_each(int bags, int perBag) =>
        Expect.Error(DomainError.InvalidElastics, () => Plan().Receive(Day, bags, perBag));

    [Fact]
    public void A_new_level_starts_the_stock_again_with_the_new_bags()
    {
        var plan = Plan(100);

        plan.NextLevel(Day.AddDays(3), bags: 1, perBag: 100);

        Assert.Equal(2, plan.Level);
        Assert.Equal(100, plan.StockOn(Day.AddDays(3)));
    }

    [Fact]
    public void Correcting_the_stock_counts_from_that_day()
    {
        var plan = Plan(100);

        plan.CorrectStock(Day.AddDays(5), 30);

        Assert.Equal(30, plan.StockOn(Day.AddDays(5)));
        Assert.Equal(22, plan.StockOn(Day.AddDays(6)));
    }

    [Fact]
    public void A_new_plan_keeps_what_was_used_with_the_old_one()
    {
        var plan = Plan(100);

        plan.ChangePlan(Day.AddDays(5), changesPerDay: 2, perChange: 2);

        Assert.Equal(60, plan.StockOn(Day.AddDays(5)));
        Assert.Equal(56, plan.StockOn(Day.AddDays(6)));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(13, 2)]
    [InlineData(4, 0)]
    [InlineData(4, 7)]
    public void The_plan_must_be_within_reason(int changesPerDay, int perChange) =>
        Expect.Error(DomainError.InvalidElastics, () => Plan().ChangePlan(Day, changesPerDay, perChange));

    [Fact]
    public void While_paused_until_resumed_nothing_is_used_and_nothing_is_alerted()
    {
        var plan = Plan(10);

        plan.Pause(Day.AddDays(1), until: null);

        Assert.True(plan.IsPausedOn(Day.AddDays(40)));
        Assert.Equal(2, plan.StockOn(Day.AddDays(40)));
        Assert.Null(plan.RunsOutOn);
        Assert.Empty(plan.AlertsFor(Day.AddDays(40)));

        plan.Resume(Day.AddDays(40));

        Assert.Equal(2, plan.StockOn(Day.AddDays(40)));
        Assert.Equal(0, plan.StockOn(Day.AddDays(41)));
    }

    [Fact]
    public void A_pause_with_a_date_ends_by_itself_and_reminds_that_day()
    {
        var plan = Plan(100);
        plan.Pause(Day, until: Day.AddDays(10));

        Assert.Equal(100, plan.StockOn(Day.AddDays(10)));
        Assert.Equal(92, plan.StockOn(Day.AddDays(11)));
        Assert.False(plan.IsPausedOn(Day.AddDays(10)));
        Expect.Kinds([AlertKind.ElasticsResume], plan.AlertsFor(Day.AddDays(10)));
        Assert.Equal(Day.AddDays(22), plan.RunsOutOn);
    }

    [Fact]
    public void A_pause_must_end_after_today() =>
        Expect.Error(DomainError.DateInPast, () => Plan().Pause(Day.AddDays(2), until: Day.AddDays(2)));

    [Fact]
    public void Any_change_after_a_pause_ended_clears_it()
    {
        var plan = Plan(100);
        plan.Pause(Day, until: Day.AddDays(2));

        plan.Receive(Day.AddDays(5), bags: 1, perBag: 10);

        Assert.False(plan.IsPaused);
        Assert.Null(plan.PausedUntil);
        // Used on days 2, 3 and 4 only.
        Assert.Equal(100 - 24 + 10, plan.StockOn(Day.AddDays(5)));
    }

    [Fact]
    public void It_comes_back_exactly_as_it_was()
    {
        var plan = Plan(100);
        plan.NextLevel(Day.AddDays(1), 2, 50);
        plan.Pause(Day.AddDays(2), Day.AddDays(9));

        var restored = ElasticsPlan.Restore(plan.ToSnapshot());

        Assert.Equal(plan.ToSnapshot(), restored.ToSnapshot());
        Assert.Equal(2, restored.Level);
        Assert.True(restored.IsPausedOn(Day.AddDays(5)));
    }

    [Fact]
    public void A_treatment_with_elastics_is_saved_and_restored_with_them()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Day, 42));
        treatment.StartElastics(Plan(50));

        var restored = Treatment.Restore(treatment.ToSnapshot());

        Assert.Equal(50, restored.Elastics?.StockOn(Day));
        restored.StopElastics();
        Assert.Null(restored.Elastics);
        Assert.Null(restored.ToSnapshot().Elastics);
    }

    [Fact]
    public void A_treatment_takes_one_elastics_plan_only()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Day, 42));
        treatment.StartElastics(Plan());

        Expect.Error(DomainError.InvalidElastics, () => treatment.StartElastics(Plan()));
    }

    [Fact]
    public void The_treatment_lists_the_elastics_alerts_with_the_others()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Day, 42));
        treatment.StartElastics(Plan(0));

        Assert.Contains(treatment.AlertsFor(Day), alert => alert.Kind == AlertKind.ElasticsRestockNeeded);
    }
}
