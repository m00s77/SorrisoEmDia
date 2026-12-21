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
        builder.Services.AddSingleton<ITreatmentRepository>(services => new SqliteTreatmentRepository(
            Path.Combine(FileSystem.AppDataDirectory, "sorriso.db3"),
            services.GetRequiredService<IDatabaseKeyProvider>()));
        builder.Services.AddSingleton<TreatmentService>();

        builder.Services.AddTransient<AppShell>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<SetupPage>();
        builder.Services.AddTransient<SetupViewModel>();

        return builder.Build();
    }
}
