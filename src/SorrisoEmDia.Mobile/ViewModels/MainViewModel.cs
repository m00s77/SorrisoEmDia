using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;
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
        nameof(NeedsRestock), nameof(RestockText), nameof(ConfirmText), nameof(CanConfirmChange), nameof(CanUndo), nameof(IsActive),
        nameof(AppointmentHero), nameof(AppointmentDetail), nameof(ShouldBook), nameof(AppointmentPassed),
    ];

    private readonly TreatmentService _treatments;
    private readonly ContactsService _contacts;
    private readonly ContactLauncher _launcher;
    private AlignerOverview? _aligners;
    private AppointmentOverview _appointment = AppointmentOverview.None;
    private ContactDetails _contactDetails = ContactDetails.Empty;
    private bool _isReady;

    public MainViewModel(TreatmentService treatments, ContactsService contacts, ContactLauncher launcher)
    {
        _treatments = treatments;
        _contacts = contacts;
        _launcher = launcher;

        ConfirmChangeCommand = Act(() => _treatments.ConfirmChangeAsync());
        UndoCommand = Act(() => _treatments.UndoChangeAsync());
        ConfirmAppointmentCommand = Act(() => _treatments.ConfirmAppointmentAsync());
    }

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
        { State: ChangeState.Counting or ChangeState.LastDay } o => $"Próxima troca: {Date(o.ChangeOn)}",
        { State: ChangeState.DueToday } => "Confirme aqui quando trocar.",
        { State: ChangeState.Late } o => $"A troca era a {Date(o.ChangeOn)}.",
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
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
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

    /// <summary>What the + next to the visit offers. Depends on what is booked and on the clinic's details.</summary>
    public IReadOnlyList<MenuOption> AppointmentOptions()
    {
        var clinicPhone = _contactDetails.Clinic.Phone;
        var booked = _appointment.State is AppointmentState.Booked or AppointmentState.Passed;
        var requests = RequestOptions();
        var options = new List<MenuOption>
        {
            requests.Count > 0
                ? new("Pedir marcação", Submenu: requests)
                : new("Pedir marcação (falta o contacto da clínica)", () => Shell.Current.GoToAsync(Routes.Settings)),
            new(booked ? "Alterar a marcação" : "Registar marcação recebida", () => Shell.Current.GoToAsync(Routes.Appointment)),
        };

        if (clinicPhone is not null && _launcher.CanCall)
            options.Add(new MenuOption("Ligar para a clínica", () => Do(() => _launcher.Call(clinicPhone))));

        if (booked)
        {
            options.Add(new MenuOption("Já fui à consulta", () => RunAsync(async () => Show(await _treatments.ConfirmAppointmentAsync()))));
            options.Add(new MenuOption("Desmarcar", () => RunAsync(async () => Show(await _treatments.CancelAppointmentAsync()))));
        }

        return options;
    }

    /// <summary>The ways to ask the clinic for a visit. Empty when no phone or email is saved yet.</summary>
    private List<MenuOption> RequestOptions()
    {
        var clinic = _contactDetails.Clinic;
        var text = RequestText();
        var options = new List<MenuOption>();

        if (clinic.Phone is { } phone)
        {
            if (_launcher.CanCall) options.Add(new MenuOption("Ligar", () => Do(() => _launcher.Call(phone))));
            if (_launcher.CanSendSms) options.Add(new MenuOption("SMS", () => Do(() => _launcher.SendSmsAsync(phone, text))));
            options.Add(new MenuOption("WhatsApp", () => Do(async () =>
            {
                if (!await _launcher.SendWhatsAppAsync(phone, text)) Error = "O WhatsApp não está instalado.";
            })));
        }

        if (clinic.Email is { } address && _launcher.CanSendEmail)
            options.Add(new MenuOption("Email", () => Do(() => _launcher.SendEmailAsync(address, "Pedido de marcação", text))));

        return options;
    }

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
