using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class MainPage : ContentPage
{
    private const string Cancel = "Cancelar";

    private readonly MainViewModel _viewModel;
    private Window? _window;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Coming back to the app on another day must update the count.
        if (_window is null && Window is { } window)
        {
            _window = window;
            _window.Resumed += async (_, _) => await LoadAsync();
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (await _viewModel.LoadAsync()) await Shell.Current.GoToAsync(Routes.Setup);
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync(Routes.Settings);

    private async void OnAppointmentClicked(object? sender, EventArgs e) =>
        await ShowMenuAsync("Próxima consulta", _viewModel.AppointmentOptions());

    private async Task ShowMenuAsync(string title, IReadOnlyList<MenuOption> options)
    {
        var chosen = await DisplayActionSheetAsync(title, Cancel, null, [.. options.Select(option => option.Text)]);
        if (options.FirstOrDefault(option => option.Text == chosen) is not { } option) return;

        if (option.Submenu is { } submenu) await ShowMenuAsync(option.Text, submenu);
        else if (option.Run is { } run) await run();
    }
}
