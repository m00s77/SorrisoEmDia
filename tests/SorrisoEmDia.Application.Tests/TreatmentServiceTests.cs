using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application.Tests;

public class TreatmentServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryRepository _repository = new();
    private readonly FixedClock _clock = new(Today);
    private readonly TreatmentService _service;

    public TreatmentServiceTests() => _service = new TreatmentService(_repository, _clock);

    private static AlignerSetup Setup(int stock = 3, int current = 1, int? total = null, DateOnly? started = null) =>
        new(started ?? Today.AddDays(-5), DaysPerAligner: 14, current, total, stock, StockAlertAt: 0);

    [Fact]
    public async Task Nothing_is_saved_before_the_setup() => Assert.Null(await _service.LoadAsync());

    [Fact]
    public async Task The_setup_is_saved_and_loaded_back()
    {
        await _service.StartAlignersAsync(Setup(current: 7, total: 20));

        var plan = (await _service.LoadAsync())?.Aligners;

        Assert.NotNull(plan);
        Assert.Equal(7, plan.CurrentNumber);
        Assert.Equal(Today.AddDays(9), plan.ChangeOn);
    }

    [Fact]
    public async Task Rejects_a_start_in_the_future_and_saves_nothing()
    {
        var error = await Assert.ThrowsAsync<DomainException>(() => _service.StartAlignersAsync(Setup(started: Today.AddDays(1))));

        Assert.Equal(DomainError.DateInFuture, error.Error);
        Assert.Equal(0, _repository.Saves);
    }

    [Fact]
    public async Task Confirming_a_change_is_saved_with_today_as_the_new_start()
    {
        await _service.StartAlignersAsync(Setup(stock: 3));

        await _service.ConfirmChangeAsync();

        var plan = (await _service.LoadAsync())!.Aligners!;
        Assert.Equal(2, plan.CurrentNumber);
        Assert.Equal(2, plan.Stock.Quantity);
        Assert.Equal(Today, plan.StartedOn);
    }

    [Fact]
    public async Task A_refused_change_leaves_the_saved_treatment_as_it_was()
    {
        await _service.StartAlignersAsync(Setup(stock: 0));

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.ConfirmChangeAsync());

        Assert.Equal(DomainError.OutOfStock, error.Error);
        Assert.Equal(1, _repository.Saves);
        Assert.Equal(1, (await _service.LoadAsync())!.Aligners!.CurrentNumber);
    }

    [Fact]
    public async Task A_change_can_be_undone()
    {
        await _service.StartAlignersAsync(Setup(stock: 3));
        await _service.ConfirmChangeAsync();

        await _service.UndoChangeAsync();

        var plan = (await _service.LoadAsync())!.Aligners!;
        Assert.Equal(1, plan.CurrentNumber);
        Assert.Equal(3, plan.Stock.Quantity);
    }

    [Fact]
    public async Task Adjustments_are_saved()
    {
        await _service.StartAlignersAsync(Setup(stock: 3));

        await _service.SetStockAsync(8);
        await _service.SetStockAlertAsync(1);
        await _service.SetDaysPerAlignerAsync(10);
        await _service.CorrectStartAsync(Today.AddDays(-2));

        var plan = (await _service.LoadAsync())!.Aligners!;
        Assert.Equal(8, plan.Stock.Quantity);
        Assert.Equal(1, plan.Stock.AlertAt);
        Assert.Equal(Today.AddDays(8), plan.ChangeOn);
    }

    [Fact]
    public async Task Keeps_the_aligners_used_before_the_app()
    {
        await _service.StartAlignersAsync(Setup());

        await _service.SetAlignersUsedAsync(12);

        Assert.Equal(13, (await _service.LoadAsync())!.Aligners!.CurrentNumber);
    }

    [Fact]
    public async Task The_start_cannot_be_moved_to_the_future()
    {
        await _service.StartAlignersAsync(Setup());

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.CorrectStartAsync(Today.AddDays(1)));

        Assert.Equal(DomainError.DateInFuture, error.Error);
    }

    [Fact]
    public async Task Changes_need_a_setup_first() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ConfirmChangeAsync());

    [Fact]
    public async Task Received_aligners_are_added_to_the_stock()
    {
        await _service.StartAlignersAsync(Setup(stock: 2));

        await _service.AddStockAsync(6);

        Assert.Equal(8, (await _service.LoadAsync())?.Aligners?.Stock.Quantity);
    }

    [Fact]
    public async Task Receiving_none_is_refused_and_saves_nothing()
    {
        await _service.StartAlignersAsync(Setup(stock: 2));
        var saves = _repository.Saves;

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.AddStockAsync(0));

        Assert.Equal(DomainError.InvalidQuantity, error.Error);
        Assert.Equal(saves, _repository.Saves);
    }
}

public class ElasticsServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryRepository _repository = new();
    private readonly FixedClock _clock = new(Today);
    private readonly TreatmentService _service;

    public ElasticsServiceTests() => _service = new TreatmentService(_repository, _clock);

    private async Task StartAsync()
    {
        await _service.StartBracesAsync(new BracesSetup(Today.AddDays(-10), 42));
        await _service.StartElasticsAsync(changesPerDay: 4, perChange: 2);
    }

    [Fact]
    public async Task Elastics_start_with_no_stock_and_ask_for_some()
    {
        await StartAsync();

        var overview = ElasticsOverview.From((await _service.LoadAsync())!.Elastics!, Today);

        Assert.Equal(1, overview.Level);
        Assert.Equal(0, overview.Stock);
        Assert.True(overview.NeedsRestock);
    }

    [Fact]
    public async Task Received_bags_are_counted_from_today_and_used_from_tomorrow()
    {
        await StartAsync();
        await _service.ReceiveElasticsAsync(bags: 2, perBag: 100);

        _clock.Today = Today.AddDays(5);
        var overview = ElasticsOverview.From((await _service.LoadAsync())!.Elastics!, _clock.Today);

        Assert.Equal(160, overview.Stock);
        Assert.Equal(20, overview.DaysLeft);
        Assert.False(overview.NeedsRestock);
    }

    [Fact]
    public async Task A_refused_change_saves_nothing()
    {
        await StartAsync();
        var saves = _repository.Saves;

        await Assert.ThrowsAsync<DomainException>(() => _service.ReceiveElasticsAsync(bags: 0, perBag: 100));

        Assert.Equal(saves, _repository.Saves);
    }

    [Fact]
    public async Task Paused_until_a_date_shows_the_date_and_no_alert()
    {
        await StartAsync();
        await _service.PauseElasticsAsync(Today.AddDays(14));

        var overview = ElasticsOverview.From((await _service.LoadAsync())!.Elastics!, Today);

        Assert.True(overview.IsPaused);
        Assert.Equal(Today.AddDays(14), overview.PausedUntil);
        Assert.False(overview.NeedsRestock);
    }

    [Fact]
    public async Task Stopping_drops_the_elastics_and_keeps_the_rest()
    {
        await StartAsync();

        var treatment = await _service.StopElasticsAsync();

        Assert.Null(treatment.Elastics);
        Assert.NotNull(treatment.Appointments);
    }

    [Fact]
    public void The_elastics_alert_follows_the_stock_switch()
    {
        var settings = NotificationSettings.Default with { Stock = false };

        Assert.False(settings.Allows(AlertKind.ElasticsRestockNeeded));
        Assert.True(settings.Allows(AlertKind.ElasticsResume));
    }
}
