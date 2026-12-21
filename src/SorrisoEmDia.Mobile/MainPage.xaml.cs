using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class MainPage : ContentPage
{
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
        if (await _viewModel.LoadAsync()) await Shell.Current.GoToAsync("//setup");
    }
}
