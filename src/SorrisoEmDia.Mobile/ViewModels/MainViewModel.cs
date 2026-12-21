using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;
using SorrisoEmDia.Infrastructure;
using SorrisoEmDia.Mobile.Services;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>
/// The main screen: only what matters day to day (next visit, aligners in stock, days to the change).
/// Everything that is set once or corrected now and then lives in <see cref="SettingsViewModel"/>.
/// </summary>
public sealed class MainViewModel : PageViewModel
{
    internal static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-PT");

    private static readonly string[] Shown =
    [
        nameof(HasAligners), nameof(AlignerHeading), nameof(Hero), nameof(Detail), nameof(StockValue), nameof(StockDetail),
        nameof(NeedsRestock), nameof(ConfirmQuestion), nameof(StockDescription), nameof(RestockText), nameof(ConfirmText), nameof(CanConfirmChange), nameof(CanUndo), nameof(IsActive),
        nameof(AppointmentHero), nameof(AppointmentDetail), nameof(ShouldBook), nameof(AppointmentPassed),
    ];

    private readonly TreatmentService _treatments;
    private readonly ContactsService _contacts;
    private readonly ContactLauncher _launcher;
    private readonly NotificationService _notifications;
    private readonly ITreatmentWidget _widget;
    private AlignerOverview? _aligners;
    private AppointmentOverview _appointment = AppointmentOverview.None;
    private ContactDetails _contactDetails = ContactDetails.Empty;
    private bool _isReady;

    public MainViewModel(
        TreatmentService treatments,
        ContactsService contacts,
        ContactLauncher launcher,
        NotificationService notifications,
        ITreatmentWidget widget,
        EncryptedDatabase database)
    {
        _database = database;
        _notifications = notifications;
        _widget = widget;
        _treatments = treatments;
        _contacts = contacts;
        _launcher = launcher;

        ConfirmChangeCommand = Act(() => _treatments.ConfirmChangeAsync());
        UndoCommand = Act(() => _treatments.UndoChangeAsync());
        ConfirmAppointmentCommand = Act(() => _treatments.ConfirmAppointmentAsync());
        OpenRepositoryCommand = new Command(async () => await Do(() => Browser.Default.OpenAsync(AppVersion.RepositoryUrl)));
    }

    private readonly EncryptedDatabase _database;
    private bool _isUnreadable;

    public ICommand OpenRepositoryCommand { get; }

    /// <summary>The saved data exists but can no longer be opened on this phone.</summary>
    public bool IsUnreadable
    {
        get => _isUnreadable;
        private set
        {
            if (Set(ref _isUnreadable, value)) OnPropertyChanged(nameof(CanOpenSettings));
        }
    }

    /// <summary>The settings read the same data, so they stay closed while it cannot be opened.</summary>
    public bool CanOpenSettings => !IsUnreadable;

    /// <summary>Called by the page once the user has confirmed. The setup comes next.</summary>
    public async Task StartOverAsync()
    {
        await _database.SetAsideAsync();
        IsUnreadable = false;
        Error = null;
    }

    public string VersionText => AppVersion.Text;

    public ICommand ConfirmChangeCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand ConfirmAppointmentCommand { get; }

    public bool IsReady { get => _isReady; private set => Set(ref _isReady, value); }

    // Next visit.

    public string AppointmentHero => _appointment switch
    {
        { State: AppointmentState.Booked, DaysUntil: 0 } => "Hoje",
        { State: AppointmentState.Booked, DaysUntil: 1 } => "Amanhã",
        { State: AppointmentState.Booked, DaysUntil: int days } => $"Daqui a {Days(days)}",
        { State: AppointmentState.Passed } => "Já passou",
        { State: AppointmentState.Expected } => "Por marcar",
        _ => "Sem consulta",
    };

    public string AppointmentDetail => _appointment switch
    {
        { State: AppointmentState.Booked, BookedFor: { } at } => DateAndTime(at),
        { State: AppointmentState.Passed, BookedFor: { } at } => $"A consulta era {DateAndTime(at)}. Já foi?",
        { State: AppointmentState.Expected, ExpectedOn: { } on } => $"Prevista para {Date(on)}.",
        _ => "Toque em + para pedir ou registar uma marcação.",
    };

    public bool ShouldBook => _appointment is { ShouldBook: true, State: AppointmentState.Expected };

    public bool AppointmentPassed => _appointment.State == AppointmentState.Passed;

    // Aligners.

    public bool HasAligners => _aligners is not null;

    public bool IsActive => _aligners is { State: not ChangeState.Finished };

    public string AlignerHeading => _aligners switch
    {
        null => string.Empty,
        { State: ChangeState.Finished } => "Alinhadores",
        { TotalAligners: int total } o => $"Alinhador {o.CurrentNumber} de {total}",
        var o => $"Alinhador {o.CurrentNumber}",
    };

    public string Hero => _aligners switch
    {
        null => string.Empty,
        { State: ChangeState.Counting } o => Days(o.DaysLeft),
        { State: ChangeState.LastDay } => "Último dia",
        { State: ChangeState.DueToday } => "Trocar hoje",
        { State: ChangeState.Late } o => $"{Days(-o.DaysLeft)} de atraso",
        _ => "Concluído",
    };

    public string Detail => _aligners switch
    {
        null => string.Empty,
        // The title no longer names the aligner, so this line does.
        { State: ChangeState.Counting or ChangeState.LastDay } o => $"{AlignerHeading}. Próxima troca: {Date(o.ChangeOn)}",
        { State: ChangeState.DueToday } => $"{AlignerHeading}. Confirme aqui quando trocar.",
        { State: ChangeState.Late } o => $"{AlignerHeading}. A troca era a {Date(o.ChangeOn)}.",
        _ => "Todos os alinhadores foram usados.",
    };

    public string StockValue => _aligners?.Stock.ToString(Portuguese) ?? string.Empty;

    public string StockDetail => _aligners?.Stock == 1 ? "alinhador por usar" : "alinhadores por usar";

    public bool NeedsRestock => _aligners?.NeedsRestock == true;

    public string RestockText => _aligners switch
    {
        { Stock: 0 } => "Este é o último alinhador que tem. Se o tratamento continua, peça mais à clínica.",
        { } o => $"Restam {o.Stock} por usar. Se o tratamento continua, peça mais à clínica.",
        _ => string.Empty,
    };

    public string ConfirmText => _aligners?.IsLastOfTreatment == true ? "Terminei o último alinhador" : "Troquei de alinhador";

    public string ConfirmQuestion => _aligners switch
    {
        { IsLastOfTreatment: true } => "Confirma que terminou o último alinhador do tratamento?",
        { } o => $"Confirma que pôs hoje o alinhador {o.CurrentNumber + 1}? Fica um a menos em stock.",
        _ => string.Empty,
    };

    public string StockDescription => $"Alinhadores em stock: {StockValue}";

    public bool CanConfirmChange => _aligners?.CanConfirmChange == true;

    public bool CanUndo => _aligners?.CanUndo == true;

    /// <returns>True when nothing is saved yet and the setup must be shown.</returns>
    public async Task<bool> LoadAsync()
    {
        try
        {
            var treatment = await _treatments.LoadAsync();
            if (treatment is null) return true;

            Show(treatment);
            Error = null;
            IsUnreadable = false;
            await RefreshReminders(treatment);
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
        }
        catch (UnreadableDatabaseException e)
        {
            // Only the user may decide to start again: the page offers it, after a confirmation.
            Debug.WriteLine(e);
            IsUnreadable = true;
            Error = "Os dados guardados já não se conseguem abrir neste telemóvel. Acontece quando a chave que os protege se perde, por exemplo depois de repor o telemóvel ou de passar a app para outro.";
            return false;
        }
        catch (Exception e)
        {
            // Never send the user to the setup here: that would replace data that may only be unreadable for now.
            Debug.WriteLine(e);
            Error = "Não foi possível abrir os dados guardados.";
        }

        try
        {
            _contactDetails = await _contacts.LoadAsync();
        }
        catch (Exception e)
        {
            // The contacts only fill in the menus: the screen still works without them.
            Debug.WriteLine(e);
        }

        IsReady = true;
        return false;
    }

    /// <summary>
    /// Each time the app opens: the reminders are planned again, which also renews them before the plan runs out,
    /// and the widget gets the current days.
    /// </summary>
    private async Task RefreshReminders(Treatment treatment)
    {
        try
        {
            _widget.Publish(treatment);
            await _notifications.RescheduleAsync();
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
        }
    }

    /// <summary>
    /// What the + next to the visit offers: first the ways to reach the clinic, then the visit itself.
    /// Depends on what is booked and on the clinic's details.
    /// </summary>
    public IReadOnlyList<MenuOption> AppointmentOptions()
    {
        var clinic = _contactDetails.Clinic;
        var text = RequestText();
        var options = new List<MenuOption>();

        if (clinic.Phone is { } phone && _launcher.CanSendSms)
            options.Add(new("Enviar SMS", "icon_sms.png", () => Do(() => _launcher.SendSmsAsync(phone, text))));
        if (clinic.Email is { } address && _launcher.CanSendEmail)
            options.Add(new("Enviar email", "icon_email.png", () => Do(() => _launcher.SendEmailAsync(address, "Pedido de marcação", text))));
        if (clinic.Phone is { } number && _launcher.CanCall)
            options.Add(new("Ligar", "icon_call.png", () => Do(() => _launcher.Call(number))));
        if (options.Count == 0)
            options.Add(new("Juntar o contacto da clínica", "icon_contact.png", () => Shell.Current.GoToAsync(Routes.Settings)));

        var booked = _appointment.State is AppointmentState.Booked or AppointmentState.Passed;
        options.Add(new(booked ? "Alterar a consulta" : "Registar consulta", "icon_calendar.png",
            () => Shell.Current.GoToAsync(Routes.Appointment), StartsGroup: true));

        if (booked)
        {
            options.Add(new("Já fui à consulta", "icon_done.png", () => RunAsync(async () => Show(await _treatments.ConfirmAppointmentAsync()))));
            options.Add(new("Desmarcar", "icon_cancel.png", () => RunAsync(async () => Show(await _treatments.CancelAppointmentAsync()))));
        }

        return options;
    }

    /// <param name="received">From the wheel, so always a whole number; the rule still refuses zero.</param>
    public async Task AddReceivedAsync(int received) =>
        await RunAsync(async () => Show(await _treatments.AddStockAsync(received)));

    private string RequestText()
    {
        var greeting = _contactDetails.Clinic.DentistName is { } dentist ? $"Olá, {dentist}." : "Olá.";
        var who = _contactDetails.User.Name is { } name ? $" Sou {name} e gostaria" : " Gostaria";
        var callBack = _contactDetails.User.Phone is { } phone ? $" Pode contactar-me pelo {phone}." : string.Empty;
        return $"{greeting}{who} de marcar uma consulta de acompanhamento do meu tratamento.{callBack} Obrigado.";
    }

    private Command Act(Func<Task<Treatment>> action) => new(async () => await RunAsync(async () => Show(await action())));

    /// <summary>Opening another app can fail (no app for it, or the phone refused): say so, never crash.</summary>
    private async Task Do(Func<Task> action)
    {
        try
        {
            Error = null;
            await action();
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = "Não foi possível abrir a aplicação. Confirme os contactos da clínica nas definições.";
        }
    }

    private Task Do(Action action) => Do(() =>
    {
        action();
        return Task.CompletedTask;
    });

    private void Show(Treatment treatment)
    {
        var today = _treatments.Today;
        _aligners = treatment.Aligners is { } plan ? AlignerOverview.From(plan, today) : null;
        _appointment = AppointmentOverview.From(treatment.Appointments, today);
        foreach (var name in Shown) OnPropertyChanged(name);
    }

    internal static string Days(int count) => count == 1 ? "1 dia" : $"{count} dias";

    internal static string Date(DateOnly day) => day.ToString("dddd, d 'de' MMMM", Portuguese);

    private static string DateAndTime(DateTime at) => $"{Date(DateOnly.FromDateTime(at))}, às {at.ToString("HH:mm", Portuguese)}";
}
