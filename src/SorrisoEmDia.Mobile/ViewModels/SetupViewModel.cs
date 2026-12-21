using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.ViewModels;

public sealed class SetupViewModel : ObservableObject
{
    private readonly TreatmentService _service;
    private string _daysPerAligner = "14";
    private string _currentNumber = "1";
    private string _totalAligners = string.Empty;
    private string _stock = "0";
    private DateTime? _startedOn;
    private bool _alertOnSecondToLast;
    private string? _error;
    private bool _isBusy;

    public SetupViewModel(TreatmentService service)
    {
        _service = service;
        Today = service.Today.ToDateTime(TimeOnly.MinValue);
        _startedOn = Today;
        StartCommand = new Command(async () => await StartAsync());
    }

    /// <summary>Raised once the treatment is saved, so the page can move on.</summary>
    public event EventHandler? Started;

    public DateTime Today { get; }

    public string DaysPerAligner { get => _daysPerAligner; set => Set(ref _daysPerAligner, value); }

    public string CurrentNumber { get => _currentNumber; set => Set(ref _currentNumber, value); }

    public string TotalAligners { get => _totalAligners; set => Set(ref _totalAligners, value); }

    public string Stock { get => _stock; set => Set(ref _stock, value); }

    public DateTime? StartedOn { get => _startedOn; set => Set(ref _startedOn, value); }

    public bool AlertOnSecondToLast { get => _alertOnSecondToLast; set => Set(ref _alertOnSecondToLast, value); }

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public bool IsNotBusy => !_isBusy;

    public ICommand StartCommand { get; }

    private async Task StartAsync()
    {
        if (_isBusy) return;

        Error = Read(out var setup);
        if (setup is null) return;

        SetBusy(true);
        try
        {
            await _service.StartAlignersAsync(setup);
            Started?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = ErrorMessages.Unexpected;
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <returns>A message for the first field that cannot be read, or null.</returns>
    private string? Read(out AlignerSetup? setup)
    {
        setup = null;

        if (!TryReadNumber(DaysPerAligner, out var days)) return "Indique quantos dias usa cada alinhador.";
        if (!TryReadNumber(CurrentNumber, out var current)) return "Indique o número do alinhador que está a usar.";
        if (StartedOn is not { } started) return "Indique quando começou este alinhador.";
        if (!TryReadNumber(Stock, out var stock)) return "Indique quantos alinhadores tem por usar.";

        int? total = null;
        if (!string.IsNullOrWhiteSpace(TotalAligners))
        {
            if (!TryReadNumber(TotalAligners, out var value)) return "O total tem de ser um número, ou ficar em branco.";
            total = value;
        }

        setup = new AlignerSetup(DateOnly.FromDateTime(started), days, current, total, stock, AlertOnSecondToLast ? 1 : 0);
        return null;
    }

    private static bool TryReadNumber(string? text, out int value) =>
        int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        OnPropertyChanged(nameof(IsNotBusy));
    }
}
