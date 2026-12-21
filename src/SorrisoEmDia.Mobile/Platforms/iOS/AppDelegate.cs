using Foundation;
using UIKit;
using UserNotifications;

namespace SorrisoEmDia.Mobile;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions)
    {
        // Like Android's allowBackup="false": the encrypted database stays out of iCloud and computer backups,
        // because the key that opens it never leaves this phone (ADR 0010).
        ExcludeFromBackup(FileSystem.AppDataDirectory);

        // Reminders also show while the app is open.
        UNUserNotificationCenter.Current.Delegate = new ForegroundReminders();

        var launched = base.FinishedLaunching(application, launchOptions);
        if (SmokeTest.Requested) _ = Task.Run(SmokeTest.RunAsync);
        return launched;
    }

    private static void ExcludeFromBackup(string directory)
    {
        Directory.CreateDirectory(directory);
        NSUrl.FromFilename(directory).SetResource(NSUrl.IsExcludedFromBackupKey, NSNumber.FromBoolean(true), out _);
    }

    private sealed class ForegroundReminders : UNUserNotificationCenterDelegate
    {
        public override void WillPresentNotification(
            UNUserNotificationCenter center, UNNotification notification, Action<UNNotificationPresentationOptions> completionHandler) =>
            completionHandler(UNNotificationPresentationOptions.Banner | UNNotificationPresentationOptions.List | UNNotificationPresentationOptions.Sound);
    }
}
