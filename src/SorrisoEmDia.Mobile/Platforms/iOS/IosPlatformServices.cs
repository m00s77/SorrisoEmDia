using SorrisoEmDia.Domain;
using SorrisoEmDia.Mobile.Services;

namespace SorrisoEmDia.Mobile;

/// <summary>
/// Hands the calendar an event file. iOS shows it and the user taps "Add": no calendar permission is needed,
/// as on Android.
/// </summary>
public sealed class IosCalendarLauncher(ILauncher launcher) : ICalendarLauncher
{
    public bool TryAdd(DateTime start, TimeSpan duration, string title, string? location)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, "consulta.ics");
        File.WriteAllText(path, CalendarFile.For(start, duration, title, location));
        _ = launcher.OpenAsync(new OpenFileRequest(title, new ReadOnlyFile(path, "text/calendar")));
        return true;
    }
}

/// <summary>
/// iOS widgets are WidgetKit extensions written in Swift, outside what .NET MAUI builds. Until there is one,
/// the app simply has no widget on iOS and the option is hidden.
/// </summary>
public sealed class IosTreatmentWidget : ITreatmentWidget
{
    public bool IsSupported => false;

    public void Publish(Treatment treatment)
    {
    }

    public bool RequestPin() => false;
}

/// <summary>The share sheet, whose "Save to Files" lets the user choose the place, as Android's picker does.</summary>
public sealed class IosBackupFileSaver(IShare share) : IBackupFileSaver
{
    public async Task<bool> SaveAsync(string suggestedName, byte[] content)
    {
        var folder = Path.Combine(FileSystem.CacheDirectory, "backup");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, suggestedName);
        await File.WriteAllBytesAsync(path, content);

        await share.RequestAsync(new ShareFileRequest("Cópia de segurança do Sorriso em Dia", new ShareFile(path)));
        return true;
    }
}
