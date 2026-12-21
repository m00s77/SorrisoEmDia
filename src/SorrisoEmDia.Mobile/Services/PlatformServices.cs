using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.Services;

// What the screens need from the phone itself. Android implementations are in Platforms/Android,
// so an iOS version only has to add its own.

/// <summary>Opens the phone's calendar with the event filled in. The user saves it, in the calendar they choose.</summary>
public interface ICalendarLauncher
{
    /// <returns>False when there is no calendar app.</returns>
    bool TryAdd(DateTime start, TimeSpan duration, string title, string? location);
}

/// <summary>The home screen widget.</summary>
public interface ITreatmentWidget
{
    /// <summary>False where the app has no widget (iOS, for now).</summary>
    bool IsSupported { get; }

    /// <summary>Gives the widget what it shows, and redraws it.</summary>
    void Publish(Treatment treatment);

    /// <returns>False when the launcher cannot add widgets on request.</returns>
    bool RequestPin();
}

/// <summary>Lets the user choose where a file goes: a folder on the phone, Google Drive, a memory card.</summary>
public interface IBackupFileSaver
{
    /// <returns>False when the user closed the picker without saving.</returns>
    Task<bool> SaveAsync(string suggestedName, byte[] content);
}

/// <summary>Whether the phone lets the app show notifications, and asking for it.</summary>
public interface INotificationPermission
{
    Task<bool> IsAllowedAsync();

    Task RequestAsync();
}
