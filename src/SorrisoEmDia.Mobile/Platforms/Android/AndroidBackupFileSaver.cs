using Android.App;
using Android.Content;
using SorrisoEmDia.Mobile.Services;

namespace SorrisoEmDia.Mobile;

/// <summary>
/// Android's "create document" picker: the user chooses the place and the name, and the app writes there
/// without any storage permission. <see cref="MainActivity"/> hands back the answer.
/// </summary>
public sealed class AndroidBackupFileSaver : IBackupFileSaver
{
    private const int RequestCode = 4301;
    private static TaskCompletionSource<Android.Net.Uri?>? _pending;

    public async Task<bool> SaveAsync(string suggestedName, byte[] content)
    {
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("No activity to show the picker.");
        var intent = new Intent(Intent.ActionCreateDocument)
            .AddCategory(Intent.CategoryOpenable)
            .SetType("application/octet-stream")
            .PutExtra(Intent.ExtraTitle, suggestedName);

        _pending = new TaskCompletionSource<Android.Net.Uri?>();
        activity.StartActivityForResult(intent, RequestCode);
        if (await _pending.Task is not { } place) return false;

        await using var stream = activity.ContentResolver!.OpenOutputStream(place, "wt")
            ?? throw new IOException("The chosen place cannot be written.");
        await stream.WriteAsync(content);
        return true;
    }

    internal static void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode == RequestCode) _pending?.TrySetResult(resultCode == Result.Ok ? data?.Data : null);
    }
}
