using System.Text.Json;
using System.Text.Json.Serialization;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// The treatment is saved as one JSON document. Version guards against reading data written by a newer app.
/// Source-generated, so it keeps working when Release builds trim unused code.
/// </summary>
internal static class TreatmentJson
{
    /// <summary>Version 2 added the elastics. Without them the document is still written as version 1.</summary>
    public const int CurrentVersion = 2;

    public static string Write(Treatment treatment)
    {
        var snapshot = treatment.ToSnapshot();
        // An older app would drop the elastics without a word: version 2 makes it refuse the document instead.
        var version = snapshot.Elastics is null ? 1 : 2;
        return JsonSerializer.Serialize(new StoredTreatment(version, snapshot), StoredJsonContext.Default.StoredTreatment);
    }

    public static Treatment Read(string json)
    {
        var stored = JsonSerializer.Deserialize(json, StoredJsonContext.Default.StoredTreatment)
            ?? throw new DomainException(DomainError.InvalidSnapshot);

        if (stored.Version is < 1 or > CurrentVersion || stored.Treatment is null)
            throw new DomainException(DomainError.InvalidSnapshot);

        return Treatment.Restore(stored.Treatment);
    }
}

internal sealed record StoredTreatment(int Version, TreatmentSnapshot Treatment);

/// <summary>Same idea as <see cref="TreatmentJson"/>, with its own version.</summary>
internal static class ContactsJson
{
    public const int CurrentVersion = 1;

    public static string Write(ContactDetails contacts) =>
        JsonSerializer.Serialize(new StoredContacts(CurrentVersion, contacts), StoredJsonContext.Default.StoredContacts);

    public static ContactDetails Read(string json)
    {
        var stored = JsonSerializer.Deserialize(json, StoredJsonContext.Default.StoredContacts)
            ?? throw new DomainException(DomainError.InvalidSnapshot);

        if (stored.Version is < 1 or > CurrentVersion || stored.Details is not { User: not null, Clinic: not null } contacts)
            throw new DomainException(DomainError.InvalidSnapshot);

        return contacts;
    }
}

internal sealed record StoredContacts(int Version, ContactDetails Details);

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(StoredTreatment))]
[JsonSerializable(typeof(StoredContacts))]
internal sealed partial class StoredJsonContext : JsonSerializerContext;
