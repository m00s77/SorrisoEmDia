using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class AppointmentPage : ContentPage
{
    private readonly AppointmentViewModel _viewModel;

    public AppointmentPage(AppointmentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        viewModel.Saved += async (_, _) => await Shell.Current.GoToAsync("..");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
