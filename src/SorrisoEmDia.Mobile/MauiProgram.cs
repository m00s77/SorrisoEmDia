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

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton<IDatabaseKeyProvider, SecureStorageKeyProvider>();
        builder.Services.AddSingleton(services => new EncryptedDatabase(
            Path.Combine(FileSystem.AppDataDirectory, "sorriso.db3"),
            services.GetRequiredService<IDatabaseKeyProvider>()));
        builder.Services.AddSingleton<ITreatmentRepository, SqliteTreatmentRepository>();
        builder.Services.AddSingleton<IContactsRepository, SqliteContactsRepository>();
        builder.Services.AddSingleton<TreatmentService>();
        builder.Services.AddSingleton<ContactsService>();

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
