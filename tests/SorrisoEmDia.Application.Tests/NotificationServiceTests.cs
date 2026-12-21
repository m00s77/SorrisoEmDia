using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application.Tests;

public class NotificationServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryRepository _repository = new();
    private readonly FixedClock _clock = new(Today);
    private readonly MemorySettings _settings = new();
    private readonly RecordingScheduler _scheduler = new();
    private readonly NotificationService _service;
    private readonly TreatmentService _treatments;

    public NotificationServiceTests()
    {
        _service = new NotificationService(_repository, _settings, _scheduler, _clock);
        _treatments = new TreatmentService(_repository, _clock);
    }

    // Started 13 days ago, 14 days each: tomorrow is the change, and the last aligner is in use.
    private Task StartAligners() =>
        _treatments.StartAlignersAsync(new AlignerSetup(Today.AddDays(-13), 14, CurrentNumber: 1, TotalAligners: null, Stock: 0, StockAlertAt: 0));

    [Fact]
    public async Task Nothing_is_planned_before_the_setup_and_old_reminders_are_cleared()
    {
        await _service.RescheduleAsync();

        Assert.NotNull(_scheduler.Last);
        Assert.Empty(_scheduler.Last);
    }

    [Fact]
    public async Task Plans_the_reminders_at_the_chosen_time()
    {
        await StartAligners();
        _settings.Save(NotificationSettings.Default with { TimeOfDay = new TimeOnly(20, 30) });

        await _service.RescheduleAsync();

        Assert.NotNull(_scheduler.Last);
        Assert.Contains(_scheduler.Last, n => n.Alert.Kind == AlertKind.AlignerChangeDue);
        Assert.Contains(_scheduler.Last, n => n.Alert.Kind == AlertKind.RestockNeeded);
        Assert.All(_scheduler.Last, n => Assert.Equal(new TimeOnly(20, 30), TimeOnly.FromDateTime(n.At)));
        Assert.Equal(Today.AddDays(23).ToDateTime(new TimeOnly(20, 30)), _scheduler.RenewAt);
    }

    [Fact]
    public async Task A_kind_turned_off_is_left_out()
    {
        await StartAligners();

        await _service.ChangeSettingsAsync(NotificationSettings.Default with { Stock = false });

        Assert.NotNull(_scheduler.Last);
        Assert.DoesNotContain(_scheduler.Last, n => n.Alert.Kind == AlertKind.RestockNeeded);
        Assert.Contains(_scheduler.Last, n => n.Alert.Kind == AlertKind.AlignerChangeDue);
        Assert.False(_settings.Load().Stock);
    }

    [Fact]
    public async Task Appointment_reminders_can_be_turned_off()
    {
        await _treatments.StartBracesAsync(new BracesSetup(Today, IntervalDays: null));
        await _treatments.BookAppointmentAsync(Today.AddDays(5).ToDateTime(new TimeOnly(15, 0)));

        await _service.RescheduleAsync();
        Assert.Contains(_scheduler.Last!, n => n.Alert.Kind == AlertKind.AppointmentTomorrow);

        await _service.ChangeSettingsAsync(NotificationSettings.Default with { Appointments = false });
        Assert.Empty(_scheduler.Last!);
    }

    private sealed class MemorySettings : INotificationSettingsStore
    {
        private NotificationSettings _saved = NotificationSettings.Default;

        public NotificationSettings Load() => _saved;

        public void Save(NotificationSettings settings) => _saved = settings;
    }

    private sealed class RecordingScheduler : INotificationScheduler
    {
        public IReadOnlyList<PlannedNotification>? Last { get; private set; }

        public DateTime RenewAt { get; private set; }

        public Task ReplaceAllAsync(IReadOnlyList<PlannedNotification> notifications, DateTime renewAt, CancellationToken cancellationToken = default)
        {
            Last = notifications;
            RenewAt = renewAt;
            return Task.CompletedTask;
        }
    }
}
