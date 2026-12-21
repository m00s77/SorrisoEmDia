using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;
using SorrisoEmDia.Mobile.Services;

namespace SorrisoEmDia.Mobile.ViewModels;

public enum SettingsTab
{
    Me,
    Dentist,
    Treatment,
    Options,
}

/// <summary>
/// Everything set once or corrected now and then, in four tabs: the user's details, the dentist's,
/// the treatment's numbers and the reminders. Treatment changes and reminders are saved at once;
/// the details, with a button.
/// </summary>
public sealed class SettingsViewModel : PageViewModel
{
    private const int MostAlignersToWarnAhead = 5;

    // Two weeks is the shortest: the reminder to book comes two weeks ahead.
    private const int FewestWeeksBetweenVisits = 2;
    private const int MostWeeksBetweenVisits = 104;

    private static readonly string[] Shown =
    [
        nameof(HasAligners), nameof(IsActive), nameof(Today), nameof(UsedValue), nameof(UsedCaption), nameof(CanLowerUsed), nameof(CanRaiseUsed), nameof(StockValue), nameof(DaysValue), nameof(AlertValue),
        nameof(CanLowerStock), nameof(CanLowerDays), nameof(CanRaiseDays), nameof(CanLowerAlert), nameof(CanRaiseAlert),
        nameof(IntervalValue), nameof(CanLowerInterval), nameof(CanRaiseInterval), nameof(KindText),
        nameof(HasWidget), nameof(HasStockReminder), nameof(StockReminderCaption),
        nameof(HasElastics), nameof(HasNoElastics), nameof(ChangesValue), nameof(PerChangeValue), nameof(ElasticsCaption),
        nameof(CanLowerChanges), nameof(CanRaiseChanges), nameof(CanLowerPerChange), nameof(CanRaisePerChange),
    ];

    // What most orthodontists ask for when they start: changed after each meal and at night, one on each side.
    private const int UsualChangesPerDay = 4;
    private const int UsualPerChange = 2;

    private readonly TreatmentService _treatments;
    private readonly ContactsService _contacts;
    private readonly NotificationService _notifications;
    private readonly ITreatmentWidget _widget;
    private readonly IMap _map;
    private readonly IClinicSearch _clinicSearch;
    private readonly DocumentService _documents;
    private readonly IFilePicker _filePicker;
    private readonly ILauncher _launcher;
    private SettingsTab _tab = SettingsTab.Me;
    private AlignerOverview? _aligners;
    private ElasticsOverview? _elastics;
    private int? _intervalDays;
    private TreatmentKind? _kind;
    private DateTime? _startedOn;
    private bool _showing;
    private string? _saved;
    private string? _notice;
    private string _name = string.Empty;
    private string _phone = string.Empty;
    private string _email = string.Empty;
    private string _clinicName = string.Empty;
    private string _address = string.Empty;
    private string _dentistName = string.Empty;
    private string _clinicPhone = string.Empty;
    private string _clinicEmail = string.Empty;
    private (double Latitude, double Longitude)? _location;
    private string _searchText = string.Empty;
    private string? _searchStatus;
    private NotificationSettings _reminders = NotificationSettings.Default;
    private bool _notificationsBlocked;
    private readonly INotificationPermission _notificationPermission;

    public SettingsViewModel(
        TreatmentService treatments,
        ContactsService contacts,
        NotificationService notifications,
        ITreatmentWidget widget,
        IMap map,
        IClinicSearch clinicSearch,
        DocumentService documents,
        IFilePicker filePicker,
        ILauncher launcher,
        INotificationPermission notificationPermission)
    {
        _notificationPermission = notificationPermission;
        _treatments = treatments;
        _contacts = contacts;
        _notifications = notifications;
        _widget = widget;
        _map = map;
        _clinicSearch = clinicSearch;
        _documents = documents;
        _filePicker = filePicker;
        _launcher = launcher;

        SelectTabCommand = new Command<SettingsTab>(tab => Tab = tab);
        UsedLessCommand = Act(() => _treatments.SetAlignersUsedAsync(Aligners.AlignersUsed - 1));
        UsedMoreCommand = Act(() => _treatments.SetAlignersUsedAsync(Aligners.AlignersUsed + 1));
        StockLessCommand = Act(() => _treatments.SetStockAsync(Aligners.Stock - 1));
        StockMoreCommand = Act(() => _treatments.SetStockAsync(Aligners.Stock + 1));
        DaysLessCommand = Act(() => _treatments.SetDaysPerAlignerAsync(Aligners.DaysPerAligner - 1));
        DaysMoreCommand = Act(() => _treatments.SetDaysPerAlignerAsync(Aligners.DaysPerAligner + 1));
        AlertLessCommand = Act(() => _treatments.SetStockAlertAsync(Aligners.StockAlertAt - 1));
        AlertMoreCommand = Act(() => _treatments.SetStockAlertAsync(Aligners.StockAlertAt + 1));
        IntervalLessCommand = Act(() => _treatments.SetAppointmentIntervalAsync(Weeks <= FewestWeeksBetweenVisits ? null : (Weeks - 1) * 7));
        IntervalMoreCommand = Act(() => _treatments.SetAppointmentIntervalAsync(Math.Max(Weeks + 1, FewestWeeksBetweenVisits) * 7));
        SaveContactsCommand = new Command(async () => await SaveContactsAsync());
        ShowOnMapCommand = new Command(async () => await OpenMapAsync(NavigationMode.None));
        DirectionsCommand = new Command(async () => await OpenMapAsync(NavigationMode.Driving));
        PinWidgetCommand = new Command(PinWidget);
        SearchClinicCommand = new Command(async () => await SearchClinicAsync());
        PickClinicCommand = new Command<ClinicResult>(PickClinic);
        AttachDocumentCommand = new Command(async () => await AttachDocumentAsync());
        OpenDocumentCommand = new Command<DocumentItem>(async item => await OpenDocumentAsync(item));
        OpenPhoneSettingsCommand = new Command(() => AppInfo.Current.ShowSettingsUI());
        StartElasticsCommand = Act(() => _treatments.StartElasticsAsync(UsualChangesPerDay, UsualPerChange));
        ChangesLessCommand = Act(() => _treatments.SetElasticsPlanAsync(Elastics.ChangesPerDay - 1, Elastics.PerChange));
        ChangesMoreCommand = Act(() => _treatments.SetElasticsPlanAsync(Elastics.ChangesPerDay + 1, Elastics.PerChange));
        PerChangeLessCommand = Act(() => _treatments.SetElasticsPlanAsync(Elastics.ChangesPerDay, Elastics.PerChange - 1));
        PerChangeMoreCommand = Act(() => _treatments.SetElasticsPlanAsync(Elastics.ChangesPerDay, Elastics.PerChange + 1));
    }

    public ICommand StartElasticsCommand { get; }
    public ICommand ChangesLessCommand { get; }
    public ICommand ChangesMoreCommand { get; }
    public ICommand PerChangeLessCommand { get; }
    public ICommand PerChangeMoreCommand { get; }

    // Elastics.

    public bool HasElastics => _elastics is not null;
    public bool HasNoElastics => _elastics is null && _kind is not null;

    public string ChangesValue => _elastics?.ChangesPerDay.ToString(MainViewModel.Portuguese) ?? string.Empty;
    public string PerChangeValue => _elastics?.PerChange.ToString(MainViewModel.Portuguese) ?? string.Empty;

    public string ElasticsCaption => _elastics is { } e
        ? $"Gasta {e.DailyUse} por dia. A app desconta-os sozinha: acerte o stock no ecrã principal quando partirem ou se perderem."
        : string.Empty;

    public bool CanLowerChanges => _elastics is { ChangesPerDay: > 1 };
    public bool CanRaiseChanges => _elastics is { ChangesPerDay: < ElasticsPlan.MostChangesPerDay };
    public bool CanLowerPerChange => _elastics is { PerChange: > 1 };
    public bool CanRaisePerChange => _elastics is { PerChange: < ElasticsPlan.MostPerChange };

    /// <summary>Called by the page once the user has confirmed.</summary>
    public Task StopElasticsAsync() => RunAsync(async () => Show(await _treatments.StopElasticsAsync()), Refresh);

    private ElasticsOverview Elastics => _elastics ?? throw new InvalidOperationException("This treatment has no elastics.");

    /// <summary>The stock reminder is about aligners, elastics or both.</summary>
    public bool HasStockReminder => HasAligners || HasElastics;

    public string StockReminderCaption => (HasAligners, HasElastics) switch
    {
        (true, true) => "Quando restam poucos alinhadores ou elásticos em casa.",
        (false, true) => "Quando os elásticos em casa chegam para uma semana ou menos.",
        _ => "Quando restam poucos alinhadores em casa.",
    };

    public ICommand SelectTabCommand { get; }
    public ICommand UsedLessCommand { get; }
    public ICommand UsedMoreCommand { get; }
    public ICommand StockLessCommand { get; }
    public ICommand StockMoreCommand { get; }
    public ICommand DaysLessCommand { get; }
    public ICommand DaysMoreCommand { get; }
    public ICommand AlertLessCommand { get; }
    public ICommand AlertMoreCommand { get; }
    public ICommand IntervalLessCommand { get; }
    public ICommand IntervalMoreCommand { get; }
    public ICommand SaveContactsCommand { get; }
    public ICommand ShowOnMapCommand { get; }
    public ICommand DirectionsCommand { get; }
    public ICommand PinWidgetCommand { get; }

    /// <summary>The widget shows the days to the aligner change: only where the app has one, and only with aligners.</summary>
    public bool HasWidget => _widget.IsSupported && _kind == TreatmentKind.ClearAligners;
    public ICommand SearchClinicCommand { get; }
    public ICommand PickClinicCommand { get; }
    public ICommand AttachDocumentCommand { get; }
    public ICommand OpenDocumentCommand { get; }

    // Documents: kept in the encrypted database, opened through a temporary copy.

    public ObservableCollection<DocumentItem> Documents { get; } = [];

    public bool HasDocuments => Documents.Count > 0;

    private string? _backupStatus;

    public string? BackupStatus
    {
        get => _backupStatus;
        private set
        {
            if (Set(ref _backupStatus, value)) OnPropertyChanged(nameof(HasBackupStatus));
        }
    }

    public bool HasBackupStatus => BackupStatus is not null;

    public void ShowBackupStatus(string message) => BackupStatus = message;
    public ICommand OpenPhoneSettingsCommand { get; }

    // Tabs.

    public SettingsTab Tab
    {
        get => _tab;
        set
        {
            if (!Set(ref _tab, value)) return;

            Error = null;
            Notice = null;
            OnPropertyChanged(nameof(IsMeTab));
            OnPropertyChanged(nameof(IsDentistTab));
            OnPropertyChanged(nameof(IsTreatmentTab));
            OnPropertyChanged(nameof(IsOptionsTab));
        }
    }

    public bool IsMeTab => Tab == SettingsTab.Me;
    public bool IsDentistTab => Tab == SettingsTab.Dentist;
    public bool IsTreatmentTab => Tab == SettingsTab.Treatment;
    public bool IsOptionsTab => Tab == SettingsTab.Options;

    /// <summary>A short message that is not an error, such as "saved".</summary>
    public string? Notice
    {
        get => _notice;
        private set
        {
            if (Set(ref _notice, value)) OnPropertyChanged(nameof(HasNotice));
        }
    }

    public bool HasNotice => Notice is not null;

    public DateTime Today => _treatments.Today.ToDateTime(TimeOnly.MinValue);

    // Treatment.

    public string KindText => _kind switch
    {
        TreatmentKind.ClearAligners => "Alinhadores",
        TreatmentKind.FixedBraces => "Aparelho fixo",
        _ => string.Empty,
    };

    public bool HasAligners => _aligners is not null;

    public bool IsActive => _aligners is { State: not ChangeState.Finished };

    /// <summary>Picking a date here corrects when the current aligner started.</summary>
    public DateTime? StartedOn
    {
        get => _startedOn;
        set
        {
            if (!Set(ref _startedOn, value) || _showing || value is not { } date || _aligners is null) return;

            var day = DateOnly.FromDateTime(date);
            if (day != _aligners.StartedOn) _ = RunAsync(async () => Show(await _treatments.CorrectStartAsync(day)), Refresh);
        }
    }

    public string UsedValue => _aligners?.AlignersUsed.ToString(MainViewModel.Portuguese) ?? string.Empty;

    /// <summary>Where the count stands in the whole treatment.</summary>
    public string UsedCaption => _aligners switch
    {
        null => string.Empty,
        { TotalAligners: int total } a => $"Está no alinhador {a.CurrentNumber} de {total}. Conte também os que usou antes de instalar a app.",
        var a => $"Está no alinhador {a.CurrentNumber}. Conte também os que usou antes de instalar a app.",
    };

    public bool CanLowerUsed => _aligners is { } a && a.AlignersUsed > a.RecordedChanges;
    public bool CanRaiseUsed => _aligners is { } a && (a.TotalAligners is not { } total || a.CurrentNumber < total);

    public string StockValue => _aligners?.Stock.ToString(MainViewModel.Portuguese) ?? string.Empty;

    public string DaysValue => _aligners?.DaysPerAligner.ToString(MainViewModel.Portuguese) ?? string.Empty;

    public string AlertValue => _aligners?.StockAlertAt switch
    {
        null => string.Empty,
        0 => "No último",
        1 => "No penúltimo",
        var n => $"Com {n} por usar",
    };

    public bool CanLowerStock => _aligners is { Stock: > 0 };
    public bool CanLowerDays => _aligners is { DaysPerAligner: > 1 };
    public bool CanRaiseDays => _aligners is { DaysPerAligner: < 365 };
    public bool CanLowerAlert => _aligners is { StockAlertAt: > 0 };
    public bool CanRaiseAlert => _aligners is { StockAlertAt: < MostAlignersToWarnAhead };

    public string IntervalValue => _intervalDays switch
    {
        null => "Sem intervalo",
        var days when days % 7 == 0 => days / 7 == 1 ? "1 semana" : $"{days / 7} semanas",
        var days => MainViewModel.Days(days.Value),
    };

    public bool CanLowerInterval => _intervalDays is not null;
    public bool CanRaiseInterval => Weeks < MostWeeksBetweenVisits;

    // Details. Plain text until saved.

    public string Name { get => _name; set => Edit(ref _name, value); }
    public string Phone { get => _phone; set => Edit(ref _phone, value); }
    public string Email { get => _email; set => Edit(ref _email, value); }
    public string ClinicName { get => _clinicName; set => Edit(ref _clinicName, value); }
    public string Address
    {
        get => _address;
        set
        {
            // A typed address no longer matches the position found by the search.
            if (Edit(ref _address, value) && !_showing) _location = null;
            OnPropertyChanged(nameof(HasAddress));
        }
    }

    public string DentistName { get => _dentistName; set => Edit(ref _dentistName, value); }
    public string ClinicPhone { get => _clinicPhone; set => Edit(ref _clinicPhone, value); }
    public string ClinicEmail { get => _clinicEmail; set => Edit(ref _clinicEmail, value); }

    public bool HasAddress => !string.IsNullOrWhiteSpace(Address) || _location is not null;

    // Clinic search. Only fills the fields in: nothing is saved until "Guardar".

    public string SearchText { get => _searchText; set => Set(ref _searchText, value ?? string.Empty); }

    public ObservableCollection<ClinicResult> SearchResults { get; } = [];

    /// <summary>"A procurar…", "Nada encontrado…" or the credit the source asks for.</summary>
    public string? SearchStatus
    {
        get => _searchStatus;
        private set
        {
            if (Set(ref _searchStatus, value)) OnPropertyChanged(nameof(HasSearchStatus));
        }
    }

    public bool HasSearchStatus => SearchStatus is not null;

    /// <summary>Shown under the button once the details are saved, until the next edit.</summary>
    public string? Saved
    {
        get => _saved;
        private set
        {
            if (Set(ref _saved, value)) OnPropertyChanged(nameof(HasSaved));
        }
    }

    public bool HasSaved => Saved is not null;

    // Reminders. Each change is saved and planned again at once.

    public bool RemindChange { get => _reminders.AlignerChange; set => ChangeReminders(_reminders with { AlignerChange = value }); }
    public bool RemindStock { get => _reminders.Stock; set => ChangeReminders(_reminders with { Stock = value }); }
    public bool RemindAppointments { get => _reminders.Appointments; set => ChangeReminders(_reminders with { Appointments = value }); }

    public TimeSpan? ReminderTime
    {
        get => _reminders.TimeOfDay.ToTimeSpan();
        set
        {
            if (value is { } time) ChangeReminders(_reminders with { TimeOfDay = TimeOnly.FromTimeSpan(time) });
        }
    }

    /// <summary>True when the phone does not let the app show notifications.</summary>
    public bool NotificationsBlocked { get => _notificationsBlocked; private set => Set(ref _notificationsBlocked, value); }

    public async Task LoadAsync()
    {
        try
        {
            if (await _treatments.LoadAsync() is { } treatment) Show(treatment);
            ShowContacts(await _contacts.LoadAsync());
            ShowReminders(_notifications.Settings);
            ShowDocuments(await _documents.ListAsync());
            NotificationsBlocked = !await _notificationPermission.IsAllowedAsync();
            Error = null;
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = "Não foi possível abrir os dados guardados.";
        }
    }

    private AlignerOverview Aligners => _aligners ?? throw new InvalidOperationException("This treatment has no aligners.");

    private int Weeks => (_intervalDays ?? 0) / 7;

    private Command Act(Func<Task<Treatment>> action) => new(async () => await RunAsync(async () => Show(await action()), Refresh));

    private async Task SaveContactsAsync()
    {
        var contacts = new ContactDetails(
            new UserProfile(Name, Phone, Email),
            new ClinicContact(ClinicName, Address, DentistName, ClinicPhone, ClinicEmail, _location?.Latitude, _location?.Longitude));

        if (await RunAsync(async () => ShowContacts(await _contacts.SaveAsync(contacts)))) Saved = "Dados guardados.";
    }

    /// <summary>Uses whatever map app the phone has: Google Maps, Petal Maps on Huawei, or another.</summary>
    private async Task OpenMapAsync(NavigationMode mode)
    {
        if (!HasAddress) return;

        var options = new MapLaunchOptions { Name = string.IsNullOrWhiteSpace(ClinicName) ? DentistName : ClinicName, NavigationMode = mode };

        try
        {
            // The position found by the search is exact; a typed address is left to the map app to find.
            if (_location is { } location)
                await _map.OpenAsync(location.Latitude, location.Longitude, options);
            else
                await _map.OpenAsync(new Placemark { Thoroughfare = Address.Trim() }, options);
        }
        catch (Exception e) when (mode != NavigationMode.None)
        {
            // Turn-by-turn directions only open in some map apps. The others still show the place.
            Debug.WriteLine(e);
            await OpenMapAsync(NavigationMode.None);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = "Não há nenhuma aplicação de mapas para abrir a morada.";
        }
    }

    private async Task SearchClinicAsync()
    {
        var text = SearchText.Trim();
        if (text.Length < 3)
        {
            SearchStatus = "Escreva pelo menos 3 letras do nome da clínica.";
            return;
        }

        SearchResults.Clear();
        SearchStatus = "A procurar…";
        IsBusy = true;
        try
        {
            var found = await _clinicSearch.SearchAsync(text);
            foreach (var suggestion in found) SearchResults.Add(new ClinicResult(suggestion));

            SearchStatus = found.Count == 0
                ? "Nada encontrado. Tente outro nome, com a localidade, ou preencha à mão."
                : Credit(found[0].Source);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            SearchStatus = "Não foi possível procurar. Veja se tem internet, ou preencha à mão.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string Credit(ClinicSource source) => source switch
    {
        ClinicSource.GooglePlaces => "Toque numa clínica para preencher os campos. " + Infrastructure.ClinicSearch.GooglePlacesClinicSearch.Attribution + ".",
        _ => "Toque numa clínica para preencher os campos. " + Infrastructure.ClinicSearch.OpenStreetMapClinicSearch.Attribution + ".",
    };

    /// <summary>Fills in what the search found and keeps what it did not, such as the dentist's name.</summary>
    private void PickClinic(ClinicResult? result)
    {
        if (result is null) return;

        var found = result.Suggestion;
        ClinicName = found.Name;
        if (found.Address is { } address) Address = address;
        if (found.Phone is { } phone) ClinicPhone = phone;
        if (found.Email is { } email) ClinicEmail = email;
        _location = found.Latitude is { } latitude && found.Longitude is { } longitude ? (latitude, longitude) : null;
        OnPropertyChanged(nameof(HasAddress));

        SearchResults.Clear();
        SearchText = string.Empty;
        SearchStatus = found.Phone is null
            ? "Campos preenchidos. Falta o telefone: confirme e complete antes de guardar."
            : "Campos preenchidos. Confirme e complete antes de guardar.";
    }

    private async Task AttachDocumentAsync()
    {
        Error = null;
        FileResult? picked;
        try
        {
            picked = await _filePicker.PickAsync(new PickOptions { PickerTitle = "Escolha o documento" });
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = "Não foi possível abrir a escolha de ficheiros.";
            return;
        }

        if (picked is null) return;

        await RunAsync(async () =>
        {
            await using var content = await picked.OpenReadAsync();
            await _documents.AddAsync(picked.FileName, picked.ContentType, content);
            ShowDocuments(await _documents.ListAsync());
            Notice = $"{picked.FileName} guardado.";
        });
    }

    /// <summary>
    /// Hands the file to an app that can show it. That app needs a real file, so a copy is written to the
    /// app's cache and the previous copies are removed first.
    /// </summary>
    private async Task OpenDocumentAsync(DocumentItem? item)
    {
        if (item is null) return;

        Error = null;
        try
        {
            var content = await _documents.ReadContentAsync(item.Document.Id);
            if (content is null)
            {
                ShowDocuments(await _documents.ListAsync());
                return;
            }

            var folder = Path.Combine(FileSystem.CacheDirectory, "documents");
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, item.Name);
            await File.WriteAllBytesAsync(path, content);

            await _launcher.OpenAsync(new OpenFileRequest(item.Name, new ReadOnlyFile(path, item.Document.ContentType)));
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = "Não há nenhuma aplicação no telemóvel para abrir este documento.";
        }
    }

    /// <summary>Called by the page once the user has confirmed.</summary>
    public async Task DeleteDocumentAsync(DocumentItem item)
    {
        await RunAsync(async () =>
        {
            await _documents.DeleteAsync(item.Document.Id);
            ShowDocuments(await _documents.ListAsync());
        });
    }

    private void ShowDocuments(IReadOnlyList<TreatmentDocument> documents)
    {
        Documents.Clear();
        foreach (var document in documents) Documents.Add(new DocumentItem(document));
        OnPropertyChanged(nameof(HasDocuments));
    }

    private void PinWidget()
    {
        Error = null;
        Notice = _widget.RequestPin()
            ? "Confirme no ecrã que aparece para pôr o widget no ecrã principal."
            : "Mantenha o dedo no ecrã principal, escolha Widgets e procure Sorriso em Dia.";
    }

    private void ChangeReminders(NotificationSettings changed)
    {
        if (_showing || changed == _reminders) return;

        _reminders = changed;
        _ = RunAsync(async () => ShowReminders(await _notifications.ChangeSettingsAsync(changed)), () => ShowReminders(_notifications.Settings));
    }

    private bool Edit(ref string field, string? value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (!Set(ref field, value ?? string.Empty, name)) return false;

        Saved = null;
        return true;
    }

    private void Show(Treatment treatment)
    {
        _kind = treatment.Kind;
        _aligners = treatment.Aligners is { } plan ? AlignerOverview.From(plan, _treatments.Today) : null;
        _intervalDays = treatment.Appointments?.IntervalDays;
        _elastics = treatment.Elastics is { } elastics ? ElasticsOverview.From(elastics, _treatments.Today) : null;
        Refresh();
    }

    private void ShowContacts(ContactDetails contacts)
    {
        _showing = true;
        try
        {
            ShowContactFields(contacts);
        }
        finally
        {
            _showing = false;
        }
    }

    private void ShowContactFields(ContactDetails contacts)
    {
        _location = contacts.Clinic.Latitude is { } latitude && contacts.Clinic.Longitude is { } longitude ? (latitude, longitude) : null;
        Name = contacts.User.Name ?? string.Empty;
        Phone = contacts.User.Phone ?? string.Empty;
        Email = contacts.User.Email ?? string.Empty;
        ClinicName = contacts.Clinic.ClinicName ?? string.Empty;
        Address = contacts.Clinic.Address ?? string.Empty;
        DentistName = contacts.Clinic.DentistName ?? string.Empty;
        ClinicPhone = contacts.Clinic.Phone ?? string.Empty;
        ClinicEmail = contacts.Clinic.Email ?? string.Empty;
    }

    private void ShowReminders(NotificationSettings settings)
    {
        _showing = true;
        try
        {
            _reminders = settings;
            OnPropertyChanged(nameof(RemindChange));
            OnPropertyChanged(nameof(RemindStock));
            OnPropertyChanged(nameof(RemindAppointments));
            OnPropertyChanged(nameof(ReminderTime));
        }
        finally
        {
            _showing = false;
        }
    }

    /// <summary>Shows the last saved values again, including after a refused change.</summary>
    private void Refresh()
    {
        _showing = true;
        try
        {
            StartedOn = _aligners?.StartedOn.ToDateTime(TimeOnly.MinValue);
            foreach (var name in Shown) OnPropertyChanged(name);
        }
        finally
        {
            _showing = false;
        }
    }
}

/// <summary>One line of the search results: the name, then what it brings.</summary>
public sealed record ClinicResult(ClinicSuggestion Suggestion)
{
    public string Name => Suggestion.Name;

    public string Details => string.Join(" · ", new[]
    {
        Suggestion.Address,
        Suggestion.Phone is null ? "sem telefone" : $"tel. {Suggestion.Phone}",
    }.Where(part => part is not null));
}

/// <summary>One line of the documents list: the name, then when it was added and its size.</summary>
public sealed record DocumentItem(TreatmentDocument Document)
{
    public string Name => Document.Name;

    public string Details
    {
        get
        {
            var added = Document.AddedAt.ToLocalTime().ToString("d MMM yyyy", MainViewModel.Portuguese);
            var size = Document.Size switch
            {
                < 1024 => $"{Document.Size} B",
                < 1024 * 1024 => $"{Document.Size / 1024.0:0} KB",
                _ => $"{Document.Size / (1024.0 * 1024):0.0} MB",
            };
            return $"{added} · {size.Replace('.', ',')}";
        }
    }
}
