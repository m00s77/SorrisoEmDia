namespace SorrisoEmDia.Mobile;

/// <summary>
/// The version comes from the project file (ApplicationDisplayVersion and ApplicationVersion), through the Android package.
/// See "Versões" in the README.
/// </summary>
internal static class AppVersion
{
    public const string RepositoryUrl = "https://github.com/m00s77/SorrisoEmDia";

    public static string Text => $"Versão {AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})";
}
