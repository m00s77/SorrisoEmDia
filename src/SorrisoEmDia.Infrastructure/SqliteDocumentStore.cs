using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using SorrisoEmDia.Application;
using SQLite;

namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// Keeps each document, content included, as a row of the encrypted database: no file of the treatment's
/// lies unencrypted on the phone, and a future backup copies one file.
/// </summary>
public sealed class SqliteDocumentStore(EncryptedDatabase database) : IDocumentStore
{
    private const string Table = EncryptedDatabase.DocumentsTable;

    public async Task<IReadOnlyList<TreatmentDocument>> ListAsync(CancellationToken cancellationToken = default)
    {
        var connection = await database.ConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<DocumentRow>(
            $"SELECT id, name, content_type, size, added_at FROM {Table} ORDER BY added_at DESC");
        return [.. rows.Select(row => row.ToDocument())];
    }

    public async Task AddAsync(TreatmentDocument document, byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(content);

        var connection = await database.ConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(
            $"INSERT INTO {Table} (id, name, content_type, size, added_at, content) VALUES (?, ?, ?, ?, ?, ?)",
            document.Id.ToString("D"),
            document.Name,
            document.ContentType,
            document.Size,
            document.AddedAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
            content);
    }

    public async Task<byte[]?> ReadContentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var connection = await database.ConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<byte[]?>($"SELECT content FROM {Table} WHERE id = ?", id.ToString("D"));
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var connection = await database.ConnectionAsync(cancellationToken);
        await connection.ExecuteAsync($"DELETE FROM {Table} WHERE id = ?", id.ToString("D"));
    }

    // Filled in by sqlite-net through reflection: keep the setters when the app is trimmed.
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    private sealed class DocumentRow
    {
        [Column("id")] public string Id { get; set; } = string.Empty;
        [Column("name")] public string Name { get; set; } = string.Empty;
        [Column("content_type")] public string ContentType { get; set; } = string.Empty;
        [Column("size")] public long Size { get; set; }
        [Column("added_at")] public string AddedAt { get; set; } = string.Empty;

        public TreatmentDocument ToDocument() => new(
            Guid.Parse(Id),
            Name,
            ContentType,
            Size,
            DateTimeOffset.Parse(AddedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));
    }
}
