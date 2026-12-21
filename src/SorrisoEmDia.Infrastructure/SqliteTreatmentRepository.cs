using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Infrastructure;

/// <summary>Keeps the treatment as one JSON document in the encrypted database.</summary>
public sealed class SqliteTreatmentRepository(EncryptedDatabase database) : ITreatmentRepository
{
    public async Task<Treatment?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var json = await database.ReadAsync(EncryptedDatabase.TreatmentTable, cancellationToken);
        return json is null ? null : TreatmentJson.Read(json);
    }

    public Task SaveAsync(Treatment treatment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(treatment);
        return database.WriteAsync(EncryptedDatabase.TreatmentTable, TreatmentJson.Write(treatment), cancellationToken);
    }
}
