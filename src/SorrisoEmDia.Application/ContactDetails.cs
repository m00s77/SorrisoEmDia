namespace SorrisoEmDia.Application;

/// <summary>The user's own details, used to sign a request for an appointment.</summary>
public sealed record UserProfile(string? Name, string? Phone, string? Email = null);

/// <summary>Who to call or write to, and where. Every field is optional.</summary>
/// <param name="Latitude">Set when the clinic was picked from a search, so the map shows the exact place.</param>
public sealed record ClinicContact(
    string? ClinicName,
    string? Address,
    string? DentistName,
    string? Phone,
    string? Email,
    double? Latitude = null,
    double? Longitude = null);

/// <summary>Kept apart from the treatment: it holds personal data and changes for other reasons.</summary>
public sealed record ContactDetails(UserProfile User, ClinicContact Clinic)
{
    public static ContactDetails Empty { get; } = new(new UserProfile(null, null, null), new ClinicContact(null, null, null, null, null));

    /// <summary>Trims every field and turns blank ones into null.</summary>
    public ContactDetails Normalized() => new(
        new UserProfile(Clean(User.Name), Clean(User.Phone), Clean(User.Email)),
        new ClinicContact(
            Clean(Clinic.ClinicName),
            Clean(Clinic.Address),
            Clean(Clinic.DentistName),
            Clean(Clinic.Phone),
            Clean(Clinic.Email),
            // A position without its other half is useless.
            HasLocation ? Clinic.Latitude : null,
            HasLocation ? Clinic.Longitude : null));

    private bool HasLocation => Clinic.Latitude is not null && Clinic.Longitude is not null;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
