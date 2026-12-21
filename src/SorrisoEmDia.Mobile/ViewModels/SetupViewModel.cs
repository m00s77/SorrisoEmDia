using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>First run: the user picks aligners or fixed braces, then fills in what that kind needs.</summary>
public sealed class SetupViewModel : ObservableObject
{
    private readonly TreatmentService _service;
    private TreatmentKind? _kind;
    private DateTime? _lastVisitOn;
    private string _weeksBetweenVisits = string.Empty;
    private string _daysPerAligner = "14";
    private string _alignersUsed = "0";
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
        _lastVisitOn = Today;
        StartCommand = new Command(async () => await StartAsync());
        ChooseAlignersCommand = new Command(() => Kind = TreatmentKind.ClearAligners);
        ChooseBracesCommand = new Command(() => Kind = TreatmentKind.FixedBraces);
        BackCommand = new Command(() => Kind = null);
    }

    public ICommand ChooseAlignersCommand { get; }
    public ICommand ChooseBracesCommand { get; }
    public ICommand BackCommand { get; }

    /// <summary>Null while the user has not chosen yet.</summary>
    public TreatmentKind? Kind
    {
        get => _kind;
        private set
        {
            if (!Set(ref _kind, value)) return;

            Error = null;
            OnPropertyChanged(nameof(IsChoosing));
            OnPropertyChanged(nameof(HasChosen));
            OnPropertyChanged(nameof(IsAligners));
            OnPropertyChanged(nameof(IsBraces));
        }
    }

    public bool IsChoosing => Kind is null;
    public bool HasChosen => Kind is not null;
    public bool IsAligners => Kind == TreatmentKind.ClearAligners;
    public bool IsBraces => Kind == TreatmentKind.FixedBraces;

    public DateTime? LastVisitOn { get => _lastVisitOn; set => Set(ref _lastVisitOn, value); }

    public string WeeksBetweenVisits { get => _weeksBetweenVisits; set => Set(ref _weeksBetweenVisits, value); }

    /// <summary>Raised once the treatment is saved, so the page can move on.</summary>
    public event EventHandler? Started;

    public DateTime Today { get; }

    public string DaysPerAligner { get => _daysPerAligner; set => Set(ref _daysPerAligner, value); }

    /// <summary>Aligners worn before the current one, for someone who starts in the middle of the treatment.</summary>
    public string AlignersUsed { get => _alignersUsed; set => Set(ref _alignersUsed, value); }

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

    /// <summary>For the restore of a backup, which the page runs through sheets.</summary>
    public void ShowError(string? message) => Error = message;

    public bool IsNotBusy => !_isBusy;

    public ICommand StartCommand { get; }

    private async Task StartAsync()
    {
        if (_isBusy) return;

        Func<Task>? start = null;
        if (IsAligners)
        {
            Error = ReadAligners(out var setup);
            if (setup is not null) start = () => _service.StartAlignersAsync(setup);
        }
        else if (IsBraces)
        {
            Error = ReadBraces(out var setup);
            if (setup is not null) start = () => _service.StartBracesAsync(setup);
        }

        if (start is null) return;

        SetBusy(true);
        try
        {
            await start();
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
    private string? ReadAligners(out AlignerSetup? setup)
    {
        setup = null;

        if (!TryReadNumber(DaysPerAligner, out var days)) return "Indique quantos dias usa cada alinhador.";
        if (!TryReadNumber(AlignersUsed, out var used)) return "Indique quantos alinhadores já utilizou (0 se está no primeiro).";
        if (StartedOn is not { } started) return "Indique o início do ciclo do alinhador.";
        if (!TryReadNumber(Stock, out var stock)) return "Indique quantos alinhadores tem por usar.";

        int? total = null;
        if (!string.IsNullOrWhiteSpace(TotalAligners))
        {
            if (!TryReadNumber(TotalAligners, out var value)) return "O total tem de ser um número, ou ficar em branco.";
            total = value;
        }

        setup = new AlignerSetup(DateOnly.FromDateTime(started), days, used + 1, total, stock, AlertOnSecondToLast ? 1 : 0);
        return null;
    }

    private string? ReadBraces(out BracesSetup? setup)
    {
        setup = null;

        if (LastVisitOn is not { } lastVisit) return "Indique a data da última consulta.";

        int? days = null;
        if (!string.IsNullOrWhiteSpace(WeeksBetweenVisits))
        {
            if (!TryReadNumber(WeeksBetweenVisits, out var weeks) || weeks is < 2 or > 104)
                return "As semanas entre consultas têm de ser de 2 a 104, ou ficar em branco.";
            days = weeks * 7;
        }

        setup = new BracesSetup(DateOnly.FromDateTime(lastVisit), days);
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
