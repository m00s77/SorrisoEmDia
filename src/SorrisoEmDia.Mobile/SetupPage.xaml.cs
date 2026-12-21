using SorrisoEmDia.Mobile.Services;
using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class SetupPage : ContentPage
{
    private readonly SetupViewModel _viewModel;
    private readonly BackupFlow _backup;

    public SetupPage(SetupViewModel viewModel, BackupFlow backup)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _backup = backup;
        viewModel.Started += async (_, _) => await Shell.Current.GoToAsync(Routes.Main);
    }

    private async void OnRestoreBackupClicked(object? sender, EventArgs e)
    {
        if (await _backup.RestoreAsync(Navigation, replacing: false) is not { } outcome) return;

        if (outcome.Succeeded) await Shell.Current.GoToAsync(Routes.Main);
        else _viewModel.ShowError(outcome.Message);
    }
}
