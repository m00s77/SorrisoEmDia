using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using SorrisoEmDia.Application;

namespace SorrisoEmDia.Infrastructure.ClinicSearch;

/// <summary>
/// Searches OpenStreetMap through Nominatim: free, no key, no Google services.
/// Follows its usage policy: one request per second at most, an identifying User-Agent,
/// a search only when the user presses the button (never while typing), and the credit shown on screen.
/// </summary>
public sealed class OpenStreetMapClinicSearch(HttpClient http) : IClinicSearch
{
    public const string Endpoint = "https://nominatim.openstreetmap.org/search";
    public const string Attribution = "Dados © contribuidores do OpenStreetMap";

    private const int MaxResults = 5;

    private static readonly TimeSpan MinimumGap = TimeSpan.FromSeconds(1);
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _lastRequest = DateTime.MinValue;

    public async Task<IReadOnlyList<ClinicSuggestion>> SearchAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        var url = $"{Endpoint}?format=jsonv2&addressdetails=1&extratags=1&limit={MaxResults}&accept-language=pt&q={Uri.EscapeDataString(text.Trim())}";

        await Gate.WaitAsync(cancellationToken);
        try
        {
            var wait = _lastRequest + MinimumGap - DateTime.UtcNow;
            if (wait > TimeSpan.Zero) await Task.Delay(wait, cancellationToken);
            _lastRequest = DateTime.UtcNow;

            using var response = await http.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            using var document = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken)
                ?? throw new HttpRequestException("Empty answer from OpenStreetMap.");
            return Read(document.RootElement);
        }
        finally
        {
            Gate.Release();
        }
    }

    internal static IReadOnlyList<ClinicSuggestion> Read(JsonElement results)
    {
        if (results.ValueKind != JsonValueKind.Array) return [];

        var suggestions = new List<ClinicSuggestion>();
        foreach (var place in results.EnumerateArray())
        {
            var displayName = Text(place, "display_name");
            var name = Text(place, "name") ?? displayName?.Split(',')[0].Trim();
            if (name is null) continue;

            var tags = place.TryGetProperty("extratags", out var extra) && extra.ValueKind == JsonValueKind.Object ? extra : default;
            suggestions.Add(new ClinicSuggestion(
                name,
                Address(place) ?? displayName,
                First(tags, "phone", "contact:phone"),
                First(tags, "email", "contact:email"),
                First(tags, "website", "contact:website"),
                Number(place, "lat"),
                Number(place, "lon"),
                ClinicSource.OpenStreetMap));
        }

        return suggestions;
    }

    /// <summary>"Rua X 12, 4400-123 Vila Nova de Gaia". Null when the place has no street.</summary>
    private static string? Address(JsonElement place)
    {
        if (!place.TryGetProperty("address", out var address) || address.ValueKind != JsonValueKind.Object) return null;

        var road = Text(address, "road") ?? Text(address, "pedestrian") ?? Text(address, "square");
        if (road is null) return null;

        var street = Text(address, "house_number") is { } number ? $"{road} {number}" : road;
        var town = Text(address, "city") ?? Text(address, "town") ?? Text(address, "village") ?? Text(address, "municipality");
        var postcode = Text(address, "postcode");
        var locality = string.Join(' ', new[] { postcode, town }.Where(part => part is not null));

        return locality.Length == 0 ? street : $"{street}, {locality}";
    }

    /// <summary>OpenStreetMap allows several values separated by ";". The first one is enough.</summary>
    private static string? First(JsonElement tags, params string[] keys)
    {
        if (tags.ValueKind != JsonValueKind.Object) return null;

        foreach (var key in keys)
        {
            if (Text(tags, key) is { } value) return value.Split(';')[0].Trim();
        }

        return null;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;

    private static double? Number(JsonElement element, string name) =>
        Text(element, name) is { } text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
}
