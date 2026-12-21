using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

/// <summary>A file kept with the treatment, such as the dentist's plan or an invoice. The content is read apart.</summary>
public sealed record TreatmentDocument(Guid Id, string Name, string ContentType, long Size, DateTimeOffset AddedAt);

/// <summary>Where the documents are kept. Each one is added and removed whole: there is no editing.</summary>
public interface IDocumentStore
{
    /// <returns>Newest first.</returns>
    Task<IReadOnlyList<TreatmentDocument>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(TreatmentDocument document, byte[] content, CancellationToken cancellationToken = default);

    /// <returns>Null when there is no such document.</returns>
    Task<byte[]?> ReadContentAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Adds, lists, opens and removes the treatment's documents. Each one stays on the phone, encrypted.</summary>
public sealed class DocumentService(IDocumentStore store, TimeProvider time)
{
    /// <summary>Large enough for a scanned plan or a photo of an invoice, small enough to keep the database quick.</summary>
    public const long MaxBytes = 20 * 1024 * 1024;

    private const string AnyFile = "application/octet-stream";

    public Task<IReadOnlyList<TreatmentDocument>> ListAsync(CancellationToken cancellationToken = default) =>
        store.ListAsync(cancellationToken);

    /// <summary>Reads the whole file and keeps it. Nothing is kept if the file is empty or too large.</summary>
    public async Task<TreatmentDocument> AddAsync(string name, string? contentType, Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        // Reading one byte past the limit tells a file that is too large without reading all of it.
        var bytes = await ReadAtMostAsync(content, MaxBytes + 1, cancellationToken);
        if (bytes.Length == 0) throw new DomainException(DomainError.DocumentEmpty);
        if (bytes.Length > MaxBytes) throw new DomainException(DomainError.DocumentTooLarge);

        var document = new TreatmentDocument(
            Guid.NewGuid(),
            CleanName(name),
            string.IsNullOrWhiteSpace(contentType) ? AnyFile : contentType.Trim(),
            bytes.Length,
            time.GetUtcNow());
        await store.AddAsync(document, bytes, cancellationToken);
        return document;
    }

    public Task<byte[]?> ReadContentAsync(Guid id, CancellationToken cancellationToken = default) =>
        store.ReadContentAsync(id, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        store.DeleteAsync(id, cancellationToken);

    /// <summary>Only the file's own name: a path from the picker must not reach the database or a temporary file.</summary>
    private static string CleanName(string? name)
    {
        var bare = Path.GetFileName((name ?? string.Empty).Replace('\\', '/').Split('/')[^1]).Trim();
        return bare.Length == 0 ? "Documento" : bare;
    }

    private static async Task<byte[]> ReadAtMostAsync(Stream content, long limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while (buffer.Length < limit && (read = await content.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, limit - buffer.Length)), cancellationToken)) > 0)
            buffer.Write(chunk, 0, read);
        return buffer.ToArray();
    }
}
