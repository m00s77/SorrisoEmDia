using System.Text.Json;
using System.Text.Json.Serialization;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// The treatment is saved as one JSON document. Version guards against reading data written by a newer app.
/// Source-generated, so it keeps working when Release builds trim unused code.
/// </summary>
internal static class TreatmentJson
{
    public const int CurrentVersion = 1;

    public static string Write(Treatment treatment) =>
        JsonSerializer.Serialize(new StoredTreatment(CurrentVersion, treatment.ToSnapshot()), StoredJsonContext.Default.StoredTreatment);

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

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(StoredTreatment))]
internal sealed partial class StoredJsonContext : JsonSerializerContext;
