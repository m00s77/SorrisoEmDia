using System.Diagnostics;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Mobile.Services;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>Records the date and time the clinic gave. Opens on the current booking, when there is one.</summary>
public sealed class AppointmentViewModel : PageViewModel
{
    private static readonly TimeSpan DefaultTime = new(9, 0, 0);
    private static readonly TimeSpan VisitLength = TimeSpan.FromHours(1);

    private readonly TreatmentService _treatments;
    private readonly ContactsService _contacts;
    private readonly ICalendarLauncher _calendar;
    private bool _addToCalendar = true;
    private DateTime? _date;
    private TimeSpan? _time = DefaultTime;
    private string _title = "Nova marcação";

    public AppointmentViewModel(TreatmentService treatments, ContactsService contacts, ICalendarLauncher calendar)
    {
        _treatments = treatments;
        _contacts = contacts;
        _calendar = calendar;
        Today = treatments.Today.ToDateTime(TimeOnly.MinValue);
        _date = Today;
        SaveCommand = new Command(async () => await SaveAsync());
    }

    /// <summary>Raised once the booking is saved, so the page can go back.</summary>
    public event EventHandler? Saved;

    public ICommand SaveCommand { get; }

    public DateTime Today { get; }

    public string Title { get => _title; private set => Set(ref _title, value); }

    public DateTime? Date { get => _date; set => Set(ref _date, value); }

    public TimeSpan? Time { get => _time; set => Set(ref _time, value); }

    /// <summary>Opens the phone's calendar after saving, with the visit filled in.</summary>
    public bool AddToCalendar { get => _addToCalendar; set => Set(ref _addToCalendar, value); }

    public async Task LoadAsync()
    {
        try
        {
            if ((await _treatments.LoadAsync())?.Appointments?.BookedFor is not { } booked) return;

            Title = "Alterar marcação";
            Date = booked.Date < Today ? Today : booked.Date;
            Time = booked.TimeOfDay;
        }
        catch (Exception e)
        {
            // Without the current booking the page still works: it starts empty.
            Debug.WriteLine(e);
        }
    }

    private async Task SaveAsync()
    {
        if (Date is not { } date || Time is not { } time)
        {
            Error = "Indique o dia e a hora da consulta.";
            return;
        }

        var when = date.Date + time;
        if (!await RunAsync(() => _treatments.BookAppointmentAsync(when))) return;

        if (AddToCalendar && !await TryAddToCalendarAsync(when))
        {
            Error = "A marcação ficou guardada, mas não há nenhuma aplicação de calendário para a acrescentar.";
            return;
        }

        Saved?.Invoke(this, EventArgs.Empty);
    }

    private async Task<bool> TryAddToCalendarAsync(DateTime when)
    {
        var clinic = ContactDetails.Empty.Clinic;
        try
        {
            clinic = (await _contacts.LoadAsync()).Clinic;
        }
        catch (Exception e)
        {
            // The event is still useful without the clinic's name and address.
            Debug.WriteLine(e);
        }

        var who = clinic.DentistName ?? clinic.ClinicName;
        var title = who is null ? "Consulta de ortodontia" : $"Consulta de ortodontia · {who}";
        return _calendar.TryAdd(when, VisitLength, title, clinic.Address ?? clinic.ClinicName);
    }
}
