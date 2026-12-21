using SorrisoEmDia.Mobile.Services;
using SorrisoEmDia.Mobile.Sheets;
using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;
    private readonly BackupFlow _backup;

    public SettingsPage(SettingsViewModel viewModel, BackupFlow backup)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _backup = backup;
    }

    private async void OnCreateBackupClicked(object? sender, EventArgs e)
    {
        if (await _backup.CreateAsync(Navigation) is { } outcome) _viewModel.ShowBackupStatus(outcome.Message);
    }

    private async void OnRestoreBackupClicked(object? sender, EventArgs e)
    {
        if (await _backup.RestoreAsync(Navigation, replacing: true) is not { } outcome) return;

        _viewModel.ShowBackupStatus(outcome.Message);
        // Everything changed: the main screen loads it again, and plans the reminders and the widget.
        if (outcome.Succeeded) await Shell.Current.GoToAsync(Routes.Main);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    private async void OnStopElasticsClicked(object? sender, EventArgs e)
    {
        if (await ConfirmSheet.ShowAsync(Navigation, "Deixei de usar elásticos", "A app deixa de contar os elásticos. O stock e o nível perdem-se; para uma pausa, use Pausar no ecrã principal.", "Deixar de usar"))
            await _viewModel.StopElasticsAsync();
    }

    private async void OnDeleteDocumentClicked(object? sender, EventArgs e)
    {
        if ((sender as ImageButton)?.CommandParameter is not DocumentItem item) return;

        if (await ConfirmSheet.ShowAsync(Navigation, "Apagar documento", $"Apagar {item.Name}? Deixa de estar no telemóvel.", "Apagar"))
            await _viewModel.DeleteDocumentAsync(item);
    }
}
