namespace SorrisoEmDia.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Shell builds these pages through the app's services, with their view models.
        Routing.RegisterRoute(Routes.Settings, typeof(SettingsPage));
        Routing.RegisterRoute(Routes.Appointment, typeof(AppointmentPage));
    }
}
