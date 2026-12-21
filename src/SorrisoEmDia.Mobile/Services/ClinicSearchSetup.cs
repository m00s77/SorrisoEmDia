using System.Reflection;
using SorrisoEmDia.Application;
using SorrisoEmDia.Infrastructure.ClinicSearch;

namespace SorrisoEmDia.Mobile.Services;

/// <summary>Google Places first when the build carries a key, OpenStreetMap otherwise or when Google fails.</summary>
public static class ClinicSearchSetup
{
    /// <summary>Nominatim asks every app to say who it is. Only the app and its public repository, never the user.</summary>
    private static string UserAgent => $"SorrisoEmDia/{AppInfo.Current.VersionString} (+{AppVersion.RepositoryUrl})";

    public static IClinicSearch Create()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

        var openStreetMap = new OpenStreetMapClinicSearch(http);
        if (GoogleKey() is not { } key) return openStreetMap;

        var options = new GooglePlacesOptions(key, AppInfo.Current.PackageName, SigningCertificate());
        return new FallbackClinicSearch(new GooglePlacesClinicSearch(http, options), openStreetMap);
    }

    public static bool HasGoogle => GoogleKey() is not null;

    private static string? GoogleKey() =>
        typeof(ClinicSearchSetup).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "GooglePlacesApiKey")?.Value is { Length: > 0 } key ? key : null;

    private static string? SigningCertificate()
    {
#if ANDROID
        return SorrisoEmDia.Mobile.Platforms.Android.SigningCertificate.Sha1();
#else
        return null;
#endif
    }
}
