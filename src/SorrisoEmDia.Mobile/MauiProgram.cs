using SorrisoEmDia.Application;
using SorrisoEmDia.Infrastructure;
using SorrisoEmDia.Mobile.Services;
using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<Controls.NumberWheel, NumberWheelHandler>());

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton<IDatabaseKeyProvider, SecureStorageKeyProvider>();
        builder.Services.AddSingleton(services => new EncryptedDatabase(
            Path.Combine(FileSystem.AppDataDirectory, "sorriso.db3"),
            services.GetRequiredService<IDatabaseKeyProvider>()));
        builder.Services.AddSingleton<SqliteTreatmentRepository>();
        builder.Services.AddSingleton<ITreatmentRepository>(services => new SyncingTreatmentRepository(
            services.GetRequiredService<SqliteTreatmentRepository>(),
            services.GetRequiredService<NotificationService>(),
            services.GetRequiredService<ITreatmentWidget>()));
        builder.Services.AddSingleton<IContactsRepository, SqliteContactsRepository>();
        builder.Services.AddSingleton<TreatmentService>();
        builder.Services.AddSingleton<ContactsService>();
        builder.Services.AddSingleton<IDocumentStore, SqliteDocumentStore>();
        builder.Services.AddSingleton<DocumentService>();
        builder.Services.AddSingleton(FilePicker.Default);

        // Reminders read the database directly: going through SyncingTreatmentRepository would plan them twice.
        builder.Services.AddSingleton(Preferences.Default);
        builder.Services.AddSingleton<INotificationSettingsStore, PreferencesNotificationSettingsStore>();
#if ANDROID
        builder.Services.AddSingleton<INotificationScheduler, Reminders.AndroidNotificationScheduler>();
        builder.Services.AddSingleton<INotificationPermission, AndroidNotificationPermission>();
        builder.Services.AddSingleton<ICalendarLauncher, AndroidCalendarLauncher>();
        builder.Services.AddSingleton<ITreatmentWidget, AndroidTreatmentWidget>();
        builder.Services.AddSingleton<IBackupFileSaver, AndroidBackupFileSaver>();
#elif IOS
        builder.Services.AddSingleton<INotificationScheduler, Reminders.IosNotificationScheduler>();
        builder.Services.AddSingleton<INotificationPermission, Reminders.IosNotificationPermission>();
        builder.Services.AddSingleton<ICalendarLauncher, IosCalendarLauncher>();
        builder.Services.AddSingleton<ITreatmentWidget, IosTreatmentWidget>();
        builder.Services.AddSingleton<IBackupFileSaver, IosBackupFileSaver>();
        builder.Services.AddSingleton(Share.Default);
#endif
        builder.Services.AddSingleton(services => new NotificationService(
            services.GetRequiredService<SqliteTreatmentRepository>(),
            services.GetRequiredService<INotificationSettingsStore>(),
            services.GetRequiredService<INotificationScheduler>(),
            services.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton<BackupService>();
        builder.Services.AddSingleton<BackupFlow>();
        builder.Services.AddSingleton(Map.Default);
        builder.Services.AddSingleton(ClinicSearchSetup.Create());

        builder.Services.AddSingleton(PhoneDialer.Default);
        builder.Services.AddSingleton(Sms.Default);
        builder.Services.AddSingleton(Email.Default);
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton<ContactLauncher>();

        builder.Services.AddTransient<AppShell>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<SetupPage>();
        builder.Services.AddTransient<SetupViewModel>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<AppointmentPage>();
        builder.Services.AddTransient<AppointmentViewModel>();

        return builder.Build();
    }
}
