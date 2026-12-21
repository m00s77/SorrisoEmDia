using SorrisoEmDia.Application;
using SorrisoEmDia.Mobile.Services;
using SorrisoEmDia.Mobile.Sheets;
using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class MainPage : ContentPage
{
    // Boxes of aligners come in a few at a time; a wheel to 50 is plenty and still quick to turn.
    private const int MostReceivedAtOnce = 50;
    private const int MostAlignersCounted = 99;

    // Counting by hand, a few bags at most.
    private const int MostElasticsCounted = 999;

    private const int MostPauseDays = 30;

    private readonly MainViewModel _viewModel;
    private readonly INotificationPermission _notificationPermission;
    private Window? _window;
    private bool _isShown;

    public MainPage(MainViewModel viewModel, INotificationPermission notificationPermission)
    {
        _notificationPermission = notificationPermission;
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isShown = true;

        // Coming back to the app on another day must update the count. Only when this page is in front:
        // coming back from a file picker over another page must not navigate away from it.
        if (_window is null && Window is { } window)
        {
            _window = window;
            _window.Resumed += async (_, _) =>
            {
                if (_isShown) await LoadAsync();
            };
        }

        await LoadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _isShown = false;
    }

    private async void OnStartOverClicked(object? sender, EventArgs e)
    {
        var confirmed = await ConfirmSheet.ShowAsync(
            Navigation,
            "Começar de novo",
            "O tratamento, os contactos e os documentos guardados não se podem recuperar sem a chave. A app volta à configuração inicial.",
            "Começar de novo");
        if (!confirmed) return;

        await _viewModel.StartOverAsync();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (await _viewModel.LoadAsync())
        {
            await Shell.Current.GoToAsync(Routes.Setup);
            return;
        }

        // Nothing to remind of until the data opens again.
        if (_viewModel.IsUnreadable) return;

        await AskForNotificationsOnceAsync();
    }

    /// <summary>
    /// iOS and Android 13+ ask the user before an app can show notifications. Asked once, after the setup;
    /// afterwards the Options tab says when they are off and opens the phone's settings.
    /// </summary>
    private async Task AskForNotificationsOnceAsync()
    {
        const string Asked = "asked-for-notifications";
        if (Preferences.Default.Get(Asked, false)) return;

        Preferences.Default.Set(Asked, true);
        await _notificationPermission.RequestAsync();
    }

    private async void OnConfirmChangeClicked(object? sender, EventArgs e)
    {
        if (await ConfirmSheet.ShowAsync(Navigation, _viewModel.ConfirmText, _viewModel.ConfirmQuestion))
            _viewModel.ConfirmChangeCommand.Execute(null);
    }

    /// <summary>The aligner stock menu: received, ask for more, correct the count. Same shape as the elastics menu.</summary>
    private async void OnStockTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel.Aligners is not { } aligners) return;

        var options = new List<MenuOption>
        {
            new("Recebi alinhadores", "icon_add.png", ReceiveAlignersAsync),
            new("Pedir alinhadores à clínica", "icon_sms.png", AskForAlignersAsync),
            new("Acertar o stock", "icon_edit.png", () => CorrectAlignersAsync(aligners.Stock)),
        };

        if (await MenuSheet.ShowAsync(Navigation, "Alinhadores", options) is { } option)
            await option.Run();
    }

    private async Task ReceiveAlignersAsync()
    {
        var received = await NumberSheet.ShowAsync(
            Navigation,
            "Alinhadores recebidos",
            "Quantos alinhadores recebeu? São somados aos que já tem em casa.",
            "Somar",
            minimum: 1,
            maximum: MostReceivedAtOnce,
            initial: 1);

        if (received is { } count) await _viewModel.AddReceivedAsync(count);
    }

    private async Task AskForAlignersAsync()
    {
        if (await MenuSheet.ShowAsync(Navigation, "Pedir alinhadores", _viewModel.AlignersRequestOptions()) is { } option)
            await option.Run();
    }

    private async Task CorrectAlignersAsync(int stock)
    {
        var counted = await NumberSheet.ShowAsync(
            Navigation,
            "Acertar o stock",
            "Quantos alinhadores tem em casa, por usar? Não conte o que está a usar agora.",
            "Guardar",
            minimum: 0,
            maximum: MostAlignersCounted,
            initial: stock);

        if (counted is { } count) await _viewModel.CorrectAlignersAsync(count);
    }

    /// <summary>
    /// The elastics menu: received, ask for more, correct the count, pause or resume, next level.
    /// Each line opens its own sheet, so a slip of the finger never changes the stock.
    /// </summary>
    private async void OnElasticsTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel.Elastics is not { } elastics) return;

        var options = new List<MenuOption>
        {
            new("Recebi elásticos", "icon_add.png", () => ReceiveElasticsAsync(elastics)),
            new("Pedir elásticos à clínica", "icon_sms.png", AskForElasticsAsync),
            new("Acertar o stock", "icon_edit.png", () => CorrectElasticsAsync(elastics)),
            elastics.IsPaused
                ? new("Retomar os elásticos", "icon_resume.png", _viewModel.ResumeElasticsAsync, StartsGroup: true)
                : new("Pausar os elásticos", "icon_pause.png", PauseElasticsAsync, StartsGroup: true),
            new($"Passar ao nível {elastics.Level + 1}", "icon_level.png", () => NextElasticsLevelAsync(elastics)),
        };

        if (await MenuSheet.ShowAsync(Navigation, "Elásticos", options) is { } option)
            await option.Run();
    }

    private async Task ReceiveElasticsAsync(ElasticsOverview elastics)
    {
        if (await BagsSheet.ShowAsync(Navigation, "Elásticos recebidos", "Quantas saquetas recebeu, e quantos elásticos traz cada uma? São somados aos que já tem.", "Somar", elastics.BagSize) is { } bags)
            await _viewModel.ReceiveElasticsAsync(bags.Bags, bags.PerBag);
    }

    private async Task AskForElasticsAsync()
    {
        if (await MenuSheet.ShowAsync(Navigation, "Pedir elásticos", _viewModel.ElasticsRequestOptions()) is { } option)
            await option.Run();
    }

    private async Task CorrectElasticsAsync(ElasticsOverview elastics)
    {
        var counted = await NumberSheet.ShowAsync(
            Navigation,
            "Acertar o stock",
            "Quantos elásticos tem em casa? Conte os das saquetas abertas e fechadas.",
            "Guardar",
            minimum: 0,
            maximum: MostElasticsCounted,
            initial: elastics.Stock);

        if (counted is { } stock) await _viewModel.CorrectElasticsAsync(stock);
    }

    private async Task PauseElasticsAsync()
    {
        var options = new List<MenuOption>
        {
            new("Até retomar", "icon_pause.png", () => _viewModel.PauseElasticsAsync(until: null)),
            new("Durante alguns dias", "icon_calendar.png", PauseForDaysAsync),
        };
        if (_viewModel.NextVisitDay is { } visit)
            options.Add(new($"Até à próxima consulta ({visit.ToString("d 'de' MMMM", MainViewModel.Portuguese)})", "icon_calendar.png", () => _viewModel.PauseElasticsAsync(visit)));

        if (await MenuSheet.ShowAsync(Navigation, "Pausar os elásticos", options) is { } option)
            await option.Run();
    }

    private async Task PauseForDaysAsync()
    {
        var days = await NumberSheet.ShowAsync(
            Navigation,
            "Pausar os elásticos",
            "Durante quantos dias? No fim, a app volta a contar e avisa nesse dia.",
            "Pausar",
            minimum: 1,
            maximum: MostPauseDays,
            initial: 7);

        if (days is { } count) await _viewModel.PauseElasticsAsync(_viewModel.Today.AddDays(count));
    }

    private async Task NextElasticsLevelAsync(ElasticsOverview elastics)
    {
        var next = elastics.Level + 1;
        if (!await ConfirmSheet.ShowAsync(
                Navigation,
                $"Passar ao nível {next}",
                $"Use quando o ortodontista mudar a força dos elásticos. Os do nível {elastics.Level} deixam de contar: o stock recomeça com os novos.",
                "Continuar"))
            return;

        if (await BagsSheet.ShowAsync(Navigation, $"Elásticos do nível {next}", "Quantas saquetas novas recebeu, e quantos elásticos traz cada uma?", "Guardar", elastics.BagSize) is { } bags)
            await _viewModel.NextElasticsLevelAsync(bags.Bags, bags.PerBag);
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync(Routes.Settings);

    private async void OnAppointmentClicked(object? sender, EventArgs e)
    {
        if (await MenuSheet.ShowAsync(Navigation, "Próxima consulta", _viewModel.AppointmentOptions()) is { } option)
            await option.Run();
    }
}
