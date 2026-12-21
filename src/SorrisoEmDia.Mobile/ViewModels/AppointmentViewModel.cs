using System.Diagnostics;
using System.Windows.Input;
using SorrisoEmDia.Application;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>Records the date and time the clinic gave. Opens on the current booking, when there is one.</summary>
public sealed class AppointmentViewModel : PageViewModel
{
    private static readonly TimeSpan DefaultTime = new(9, 0, 0);

    private readonly TreatmentService _treatments;
    private DateTime? _date;
    private TimeSpan? _time = DefaultTime;
    private string _title = "Nova marcação";

    public AppointmentViewModel(TreatmentService treatments)
    {
        _treatments = treatments;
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

        if (await RunAsync(() => _treatments.BookAppointmentAsync(date.Date + time))) Saved?.Invoke(this, EventArgs.Empty);
    }
}
