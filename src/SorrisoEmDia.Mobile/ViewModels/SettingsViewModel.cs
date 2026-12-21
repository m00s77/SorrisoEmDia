using System.Diagnostics;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>
/// Everything set once or corrected now and then: the treatment's numbers, the visits' interval,
/// the user's details and the clinic's. Treatment changes are saved at once; the details, with a button.
/// </summary>
public sealed class SettingsViewModel : PageViewModel
{
    private const int MostAlignersToWarnAhead = 5;

    // Two weeks is the shortest: the reminder to book comes two weeks ahead.
    private const int FewestWeeksBetweenVisits = 2;
    private const int MostWeeksBetweenVisits = 104;

    private static readonly string[] Shown =
    [
        nameof(HasAligners), nameof(IsActive), nameof(Today), nameof(StockValue), nameof(DaysValue), nameof(AlertValue),
        nameof(CanLowerStock), nameof(CanLowerDays), nameof(CanRaiseDays), nameof(CanLowerAlert), nameof(CanRaiseAlert),
        nameof(IntervalValue), nameof(CanLowerInterval), nameof(CanRaiseInterval), nameof(KindText),
    ];

    private readonly TreatmentService _treatments;
    private readonly ContactsService _contacts;
    private AlignerOverview? _aligners;
    private int? _intervalDays;
    private TreatmentKind? _kind;
    private DateTime? _startedOn;
    private bool _showing;
    private string? _saved;
    private string _name = string.Empty;
    private string _phone = string.Empty;
    private string _clinicName = string.Empty;
    private string _address = string.Empty;
    private string _dentistName = string.Empty;
    private string _clinicPhone = string.Empty;
    private string _clinicEmail = string.Empty;

    public SettingsViewModel(TreatmentService treatments, ContactsService contacts)
    {
        _treatments = treatments;
        _contacts = contacts;

        StockLessCommand = Act(() => _treatments.SetStockAsync(Aligners.Stock - 1));
        StockMoreCommand = Act(() => _treatments.SetStockAsync(Aligners.Stock + 1));
        DaysLessCommand = Act(() => _treatments.SetDaysPerAlignerAsync(Aligners.DaysPerAligner - 1));
        DaysMoreCommand = Act(() => _treatments.SetDaysPerAlignerAsync(Aligners.DaysPerAligner + 1));
        AlertLessCommand = Act(() => _treatments.SetStockAlertAsync(Aligners.StockAlertAt - 1));
        AlertMoreCommand = Act(() => _treatments.SetStockAlertAsync(Aligners.StockAlertAt + 1));
        IntervalLessCommand = Act(() => _treatments.SetAppointmentIntervalAsync(Weeks <= FewestWeeksBetweenVisits ? null : (Weeks - 1) * 7));
        IntervalMoreCommand = Act(() => _treatments.SetAppointmentIntervalAsync(Math.Max(Weeks + 1, FewestWeeksBetweenVisits) * 7));
        SaveContactsCommand = new Command(async () => await SaveContactsAsync());
    }

    public ICommand StockLessCommand { get; }
    public ICommand StockMoreCommand { get; }
    public ICommand DaysLessCommand { get; }
    public ICommand DaysMoreCommand { get; }
    public ICommand AlertLessCommand { get; }
    public ICommand AlertMoreCommand { get; }
    public ICommand IntervalLessCommand { get; }
    public ICommand IntervalMoreCommand { get; }
    public ICommand SaveContactsCommand { get; }

    public DateTime Today => _treatments.Today.ToDateTime(TimeOnly.MinValue);

    public string KindText => _kind switch
    {
        TreatmentKind.ClearAligners => "Alinhadores",
        TreatmentKind.FixedBraces => "Aparelho fixo",
        _ => string.Empty,
    };

    // Treatment.

    public bool HasAligners => _aligners is not null;

    public bool IsActive => _aligners is { State: not ChangeState.Finished };

    /// <summary>Picking a date here corrects when the current aligner started.</summary>
    public DateTime? StartedOn
    {
        get => _startedOn;
        set
        {
            if (!Set(ref _startedOn, value) || _showing || value is not { } date || _aligners is null) return;

            var day = DateOnly.FromDateTime(date);
            if (day != _aligners.StartedOn) _ = RunAsync(async () => Show(await _treatments.CorrectStartAsync(day)), Refresh);
        }
    }

    public string StockValue => _aligners?.Stock.ToString(MainViewModel.Portuguese) ?? string.Empty;

    public string DaysValue => _aligners?.DaysPerAligner.ToString(MainViewModel.Portuguese) ?? string.Empty;

    public string AlertValue => _aligners?.StockAlertAt switch
    {
        null => string.Empty,
        0 => "No último",
        1 => "No penúltimo",
        var n => $"Com {n} por usar",
    };

    public bool CanLowerStock => _aligners is { Stock: > 0 };
    public bool CanLowerDays => _aligners is { DaysPerAligner: > 1 };
    public bool CanRaiseDays => _aligners is { DaysPerAligner: < 365 };
    public bool CanLowerAlert => _aligners is { StockAlertAt: > 0 };
    public bool CanRaiseAlert => _aligners is { StockAlertAt: < MostAlignersToWarnAhead };

    // Visits.

    public string IntervalValue => _intervalDays switch
    {
        null => "Sem intervalo",
        var days when days % 7 == 0 => days / 7 == 1 ? "1 semana" : $"{days / 7} semanas",
        var days => MainViewModel.Days(days.Value),
    };

    public bool CanLowerInterval => _intervalDays is not null;
    public bool CanRaiseInterval => Weeks < MostWeeksBetweenVisits;

    // Details. Plain text until saved.

    public string Name { get => _name; set => Edit(ref _name, value); }
    public string Phone { get => _phone; set => Edit(ref _phone, value); }
    public string ClinicName { get => _clinicName; set => Edit(ref _clinicName, value); }
    public string Address { get => _address; set => Edit(ref _address, value); }
    public string DentistName { get => _dentistName; set => Edit(ref _dentistName, value); }
    public string ClinicPhone { get => _clinicPhone; set => Edit(ref _clinicPhone, value); }
    public string ClinicEmail { get => _clinicEmail; set => Edit(ref _clinicEmail, value); }

    /// <summary>Shown under the button once the details are saved, until the next edit.</summary>
    public string? Saved
    {
        get => _saved;
        private set
        {
            if (Set(ref _saved, value)) OnPropertyChanged(nameof(HasSaved));
        }
    }

    public bool HasSaved => Saved is not null;

    public async Task LoadAsync()
    {
        try
        {
            if (await _treatments.LoadAsync() is { } treatment) Show(treatment);
            ShowContacts(await _contacts.LoadAsync());
            Error = null;
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = "Não foi possível abrir os dados guardados.";
        }
    }

    private AlignerOverview Aligners => _aligners ?? throw new InvalidOperationException("This treatment has no aligners.");

    private int Weeks => (_intervalDays ?? 0) / 7;

    private Command Act(Func<Task<Treatment>> action) => new(async () => await RunAsync(async () => Show(await action()), Refresh));

    private async Task SaveContactsAsync()
    {
        var contacts = new ContactDetails(
            new UserProfile(Name, Phone),
            new ClinicContact(ClinicName, Address, DentistName, ClinicPhone, ClinicEmail));

        if (await RunAsync(async () => ShowContacts(await _contacts.SaveAsync(contacts)))) Saved = "Dados guardados.";
    }

    private void Edit(ref string field, string? value)
    {
        if (Set(ref field, value ?? string.Empty)) Saved = null;
    }

    private void Show(Treatment treatment)
    {
        _kind = treatment.Kind;
        _aligners = treatment.Aligners is { } plan ? AlignerOverview.From(plan, _treatments.Today) : null;
        _intervalDays = treatment.Appointments?.IntervalDays;
        Refresh();
    }

    private void ShowContacts(ContactDetails contacts)
    {
        Name = contacts.User.Name ?? string.Empty;
        Phone = contacts.User.Phone ?? string.Empty;
        ClinicName = contacts.Clinic.ClinicName ?? string.Empty;
        Address = contacts.Clinic.Address ?? string.Empty;
        DentistName = contacts.Clinic.DentistName ?? string.Empty;
        ClinicPhone = contacts.Clinic.Phone ?? string.Empty;
        ClinicEmail = contacts.Clinic.Email ?? string.Empty;
    }

    /// <summary>Shows the last saved values again, including after a refused change.</summary>
    private void Refresh()
    {
        _showing = true;
        try
        {
            StartedOn = _aligners?.StartedOn.ToDateTime(TimeOnly.MinValue);
            foreach (var name in Shown) OnPropertyChanged(name);
        }
        finally
        {
            _showing = false;
        }
    }
}
