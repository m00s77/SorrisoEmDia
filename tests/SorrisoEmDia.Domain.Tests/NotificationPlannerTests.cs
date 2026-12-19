namespace SorrisoEmDia.Domain.Tests;

public class NotificationPlannerTests
{
    private static readonly DateOnly Start = new(2026, 12, 19);
    private static readonly TimeOnly Evening = new(20, 0);

    private static Treatment Aligners(int stock) => Treatment.ForClearAligners(new AlignerChangePlan(Start, 14, new Supply(stock)));

    private static DateTime At(DateOnly day, int hour) => day.ToDateTime(new TimeOnly(hour, 0));

    private static DateOnly[] DaysOf(AlertKind kind, IEnumerable<PlannedNotification> planned) =>
        [.. planned.Where(item => item.Alert.Kind == kind).Select(item => DateOnly.FromDateTime(item.At))];

    [Fact]
    public void Plans_the_last_day_once_and_then_every_day_until_confirmed()
    {
        var planned = NotificationPlanner.Plan(Aligners(stock: 5), At(Start, 9), Evening, horizonDays: 17);

        Expect.Same([Start.AddDays(13)], DaysOf(AlertKind.AlignerLastDay, planned));
        Expect.Same([Start.AddDays(14), Start.AddDays(15), Start.AddDays(16)], DaysOf(AlertKind.AlignerChangeDue, planned));
        Assert.All(planned, item => Assert.Equal(Evening, TimeOnly.FromDateTime(item.At)));
    }

    [Fact]
    public void Reminds_about_stock_the_day_after_the_change_and_then_weekly()
    {
        var planned = NotificationPlanner.Plan(Aligners(stock: 0), At(Start, 21), Evening, horizonDays: 14);

        Expect.Same([Start.AddDays(1), Start.AddDays(8)], DaysOf(AlertKind.RestockNeeded, planned));
    }

    [Fact]
    public void Planning_again_later_never_adds_reminders()
    {
        var treatment = Aligners(stock: 0);
        var firstTime = NotificationPlanner.Plan(treatment, At(Start, 9), Evening, horizonDays: 30);

        var later = NotificationPlanner.Plan(treatment, At(Start.AddDays(3), 9), Evening, horizonDays: 27);

        Expect.Same(firstTime.Where(item => item.At > At(Start.AddDays(3), 9)), later);
    }

    [Fact]
    public void Never_plans_in_the_past()
    {
        var now = At(Start.AddDays(14), 20); // exactly the reminder time

        var planned = NotificationPlanner.Plan(Aligners(stock: 5), now, Evening, horizonDays: 3);

        Assert.All(planned, item => Assert.True(item.At > now));
        Assert.Equal(2, planned.Count);
    }

    [Fact]
    public void Rejects_an_empty_horizon() =>
        Expect.Error(DomainError.InvalidHorizon, () => NotificationPlanner.Plan(Aligners(1), At(Start, 9), Evening, horizonDays: 0));
}
