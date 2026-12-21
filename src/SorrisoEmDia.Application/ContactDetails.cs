namespace SorrisoEmDia.Application;

/// <summary>The user's own details, used to sign a request for an appointment.</summary>
public sealed record UserProfile(string? Name, string? Phone);

/// <summary>Who to call or write to. Every field is optional.</summary>
public sealed record ClinicContact(string? ClinicName, string? Address, string? DentistName, string? Phone, string? Email);

/// <summary>Kept apart from the treatment: it holds personal data and changes for other reasons.</summary>
public sealed record ContactDetails(UserProfile User, ClinicContact Clinic)
{
    public static ContactDetails Empty { get; } = new(new UserProfile(null, null), new ClinicContact(null, null, null, null, null));

    /// <summary>Trims every field and turns blank ones into null.</summary>
    public ContactDetails Normalized() => new(
        new UserProfile(Clean(User.Name), Clean(User.Phone)),
        new ClinicContact(Clean(Clinic.ClinicName), Clean(Clinic.Address), Clean(Clinic.DentistName), Clean(Clinic.Phone), Clean(Clinic.Email)));

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
