using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SorrisoEmDia.Application;

namespace SorrisoEmDia.Infrastructure.ClinicSearch;

/// <param name="ApiKey">Restricted to Places API (New) and to the Android app. Never in the repository.</param>
/// <param name="AndroidPackage">With <paramref name="AndroidCertSha1"/>, lets Google check the key's Android restriction.</param>
/// <param name="AndroidCertSha1">SHA-1 of the signing certificate, in hexadecimal without colons.</param>
public sealed record GooglePlacesOptions(string ApiKey, string? AndroidPackage, string? AndroidCertSha1);

/// <summary>
/// Searches Google Places (Text Search, New). Asks for the phone, so each search counts in the
/// Enterprise tier (1,000 free a month): keep the key's daily quota at 32. Has no email field.
/// When the quota is used up Google answers 429, and <see cref="FallbackClinicSearch"/> moves on to OpenStreetMap.
/// </summary>
public sealed class GooglePlacesClinicSearch(HttpClient http, GooglePlacesOptions options) : IClinicSearch
{
    public const string Endpoint = "https://places.googleapis.com/v1/places:searchText";
    public const string Attribution = "Resultados do Google";

    // Only what the screen uses: each extra field can move the request to a dearer tier.
    private const string FieldMask =
        "places.displayName,places.formattedAddress,places.location,places.nationalPhoneNumber,places.internationalPhoneNumber,places.websiteUri";

    public async Task<IReadOnlyList<ClinicSuggestion>> SearchAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = JsonContent.Create(
                new SearchBody(text.Trim(), "pt", "PT", 5),
                PlacesJsonContext.Default.SearchBody),
        };
        request.Headers.Add("X-Goog-Api-Key", options.ApiKey);
        request.Headers.Add("X-Goog-FieldMask", FieldMask);
        if (options.AndroidPackage is { } package) request.Headers.Add("X-Android-Package", package);
        if (options.AndroidCertSha1 is { } cert) request.Headers.Add("X-Android-Cert", cert);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken)
            ?? throw new HttpRequestException("Empty answer from Google Places.");
        return Read(document.RootElement);
    }

    internal static IReadOnlyList<ClinicSuggestion> Read(JsonElement root)
    {
        if (!root.TryGetProperty("places", out var places) || places.ValueKind != JsonValueKind.Array) return [];

        var suggestions = new List<ClinicSuggestion>();
        foreach (var place in places.EnumerateArray())
        {
            var name = place.TryGetProperty("displayName", out var displayName) ? Text(displayName, "text") : null;
            if (name is null) continue;

            var location = place.TryGetProperty("location", out var l) && l.ValueKind == JsonValueKind.Object ? l : default;
            suggestions.Add(new ClinicSuggestion(
                name,
                Text(place, "formattedAddress"),
                Text(place, "nationalPhoneNumber") ?? Text(place, "internationalPhoneNumber"),
                Email: null,
                Text(place, "websiteUri"),
                Number(location, "latitude"),
                Number(location, "longitude"),
                ClinicSource.GooglePlaces));
        }

        return suggestions;
    }

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;

    private static double? Number(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : null;
}

internal sealed record SearchBody(string TextQuery, string LanguageCode, string RegionCode, int PageSize);

/// <summary>Google's names are camelCase ("textQuery"), unlike the app's own stored JSON.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SearchBody))]
internal sealed partial class PlacesJsonContext : JsonSerializerContext;
