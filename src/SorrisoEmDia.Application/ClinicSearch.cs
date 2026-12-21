namespace SorrisoEmDia.Application;

public enum ClinicSource
{
    OpenStreetMap,
    GooglePlaces,
}

/// <summary>
/// A place found by name. Only suggests values: the user confirms or corrects them before saving.
/// Phone and email are often missing, above all in OpenStreetMap.
/// </summary>
public sealed record ClinicSuggestion(
    string Name,
    string? Address,
    string? Phone,
    string? Email,
    string? Website,
    double? Latitude,
    double? Longitude,
    ClinicSource Source);

/// <summary>
/// Looks up clinics by name. Only the text typed by the user leaves the phone: never the user's own details.
/// </summary>
public interface IClinicSearch
{
    Task<IReadOnlyList<ClinicSuggestion>> SearchAsync(string text, CancellationToken cancellationToken = default);
}

/// <summary>
/// Tries the first source and, if it fails (no key, daily quota used up, network error), the second one.
/// An empty answer is an answer: it does not move on to the second source.
/// </summary>
public sealed class FallbackClinicSearch(IClinicSearch first, IClinicSearch second) : IClinicSearch
{
    public async Task<IReadOnlyList<ClinicSuggestion>> SearchAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            return await first.SearchAsync(text, cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return await second.SearchAsync(text, cancellationToken);
        }
    }
}
