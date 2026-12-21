using SorrisoEmDia.Mobile.Services;
using SorrisoEmDia.Mobile.Sheets;
using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class MainPage : ContentPage
{
    // Boxes of aligners come in a few at a time; a wheel to 50 is plenty and still quick to turn.
    private const int MostReceivedAtOnce = 50;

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

    private async void OnStockTapped(object? sender, TappedEventArgs e)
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

    private async void OnSettingsClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync(Routes.Settings);

    private async void OnAppointmentClicked(object? sender, EventArgs e)
    {
        if (await MenuSheet.ShowAsync(Navigation, "Próxima consulta", _viewModel.AppointmentOptions()) is { } option)
            await option.Run();
    }
}
