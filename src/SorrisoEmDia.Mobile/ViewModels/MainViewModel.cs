using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private const int MostAlignersToWarnAhead = 5;

    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-PT");

    private static readonly string[] Shown =
    [
        nameof(Heading), nameof(Hero), nameof(Detail), nameof(StockText), nameof(NeedsRestock), nameof(RestockText),
        nameof(ConfirmText), nameof(CanConfirmChange), nameof(CanUndo), nameof(IsActive), nameof(Today),
        nameof(StockValue), nameof(DaysValue), nameof(AlertValue),
        nameof(CanLowerStock), nameof(CanLowerDays), nameof(CanRaiseDays), nameof(CanLowerAlert), nameof(CanRaiseAlert),
    ];

    private readonly TreatmentService _service;
    private AlignerOverview? _overview;
    private DateTime? _startedOn;
    private bool _showing;
    private bool _isBusy;
    private bool _isReady;
    private string? _error;

    public MainViewModel(TreatmentService service)
    {
        _service = service;

        ConfirmChangeCommand = Act(() => _service.ConfirmChangeAsync());
        UndoCommand = Act(() => _service.UndoChangeAsync());
        StockLessCommand = Act(() => _service.SetStockAsync(Current.Stock - 1));
        StockMoreCommand = Act(() => _service.SetStockAsync(Current.Stock + 1));
        DaysLessCommand = Act(() => _service.SetDaysPerAlignerAsync(Current.DaysPerAligner - 1));
        DaysMoreCommand = Act(() => _service.SetDaysPerAlignerAsync(Current.DaysPerAligner + 1));
        AlertLessCommand = Act(() => _service.SetStockAlertAsync(Current.StockAlertAt - 1));
        AlertMoreCommand = Act(() => _service.SetStockAlertAsync(Current.StockAlertAt + 1));
    }

    public ICommand ConfirmChangeCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand StockLessCommand { get; }
    public ICommand StockMoreCommand { get; }
    public ICommand DaysLessCommand { get; }
    public ICommand DaysMoreCommand { get; }
    public ICommand AlertLessCommand { get; }
    public ICommand AlertMoreCommand { get; }

    public bool IsReady { get => _isReady; private set => Set(ref _isReady, value); }

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public DateTime Today => _service.Today.ToDateTime(TimeOnly.MinValue);

    /// <summary>Picking a date here corrects when the current aligner started.</summary>
    public DateTime? StartedOn
    {
        get => _startedOn;
        set
        {
            if (!Set(ref _startedOn, value) || _showing || value is not { } date || _overview is null) return;

            var day = DateOnly.FromDateTime(date);
            if (day != _overview.StartedOn) _ = RunAsync(() => _service.CorrectStartAsync(day));
        }
    }

    public bool IsActive => _overview is { State: not ChangeState.Finished };

    public string Heading => _overview switch
    {
        null => string.Empty,
        { State: ChangeState.Finished } => "Alinhadores",
        { TotalAligners: int total } o => $"Alinhador {o.CurrentNumber} de {total}",
        var o => $"Alinhador {o.CurrentNumber}",
    };

    public string Hero => _overview switch
    {
        null => string.Empty,
        { State: ChangeState.Counting } o => Days(o.DaysLeft),
        { State: ChangeState.LastDay } => "Último dia",
        { State: ChangeState.DueToday } => "Trocar hoje",
        { State: ChangeState.Late } o => $"{Days(-o.DaysLeft)} de atraso",
        _ => "Concluído",
    };

    public string Detail => _overview switch
    {
        null => string.Empty,
        { State: ChangeState.Counting or ChangeState.LastDay } o => $"Próxima troca: {Date(o.ChangeOn)}",
        { State: ChangeState.DueToday } => "Confirme aqui quando trocar.",
        { State: ChangeState.Late } o => $"A troca era a {Date(o.ChangeOn)}.",
        _ => "Todos os alinhadores foram usados.",
    };

    public string StockText => _overview is { } o ? $"{o.Stock} em stock" : string.Empty;

    public bool NeedsRestock => _overview?.NeedsRestock == true;

    public string RestockText => _overview switch
    {
        { Stock: 0 } => "Este é o último alinhador que tem. Se o tratamento continua, peça mais à clínica.",
        { } o => $"Restam {o.Stock} por usar. Se o tratamento continua, peça mais à clínica.",
        _ => string.Empty,
    };

    public string ConfirmText => _overview?.IsLastOfTreatment == true ? "Terminei o último alinhador" : "Troquei de alinhador";

    public bool CanConfirmChange => _overview?.CanConfirmChange == true;

    public bool CanUndo => _overview?.CanUndo == true;

    public string StockValue => _overview?.Stock.ToString(Portuguese) ?? string.Empty;

    public string DaysValue => _overview?.DaysPerAligner.ToString(Portuguese) ?? string.Empty;

    public string AlertValue => _overview?.StockAlertAt switch
    {
        null => string.Empty,
        0 => "No último",
        1 => "No penúltimo",
        var n => $"Com {n} por usar",
    };

    public bool CanLowerStock => _overview is { Stock: > 0 };
    public bool CanLowerDays => _overview is { DaysPerAligner: > 1 };
    public bool CanRaiseDays => _overview is { DaysPerAligner: < 365 };
    public bool CanLowerAlert => _overview is { StockAlertAt: > 0 };
    public bool CanRaiseAlert => _overview is { StockAlertAt: < MostAlignersToWarnAhead };

    /// <returns>True when nothing is saved yet and the setup must be shown.</returns>
    public async Task<bool> LoadAsync()
    {
        try
        {
            var treatment = await _service.LoadAsync();
            if (treatment is null) return true;

            Show(treatment);
            Error = treatment.Aligners is null ? "Este tipo de tratamento ainda não é suportado." : null;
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

        IsReady = true;
        return false;
    }

    private AlignerOverview Current => _overview ?? throw new InvalidOperationException("Nothing is loaded yet.");

    private Command Act(Func<Task<Treatment>> action) => new(async () => await RunAsync(action));

    private async Task RunAsync(Func<Task<Treatment>> action)
    {
        if (_isBusy || _overview is null) return;

        _isBusy = true;
        Error = null;
        try
        {
            Show(await action());
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
            Refresh();
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = ErrorMessages.Unexpected;
            Refresh();
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void Show(Treatment treatment)
    {
        _overview = treatment.Aligners is { } plan ? AlignerOverview.From(plan, _service.Today) : null;
        Refresh();
    }

    /// <summary>Shows the last saved values again, including after a refused change.</summary>
    private void Refresh()
    {
        _showing = true;
        try
        {
            StartedOn = _overview?.StartedOn.ToDateTime(TimeOnly.MinValue);
            foreach (var name in Shown) OnPropertyChanged(name);
        }
        finally
        {
            _showing = false;
        }
    }

    private static string Days(int count) => count == 1 ? "1 dia" : $"{count} dias";

    private static string Date(DateOnly day) => day.ToString("dddd, d 'de' MMMM", Portuguese);
}
