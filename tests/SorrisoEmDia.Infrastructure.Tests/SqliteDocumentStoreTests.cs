using SorrisoEmDia.Application;

namespace SorrisoEmDia.Infrastructure.Tests;

public sealed class SqliteDocumentStoreTests : IDisposable
{
    private static readonly byte[] Key = [.. Enumerable.Range(1, 32).Select(i => (byte)i)];
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"sorriso-{Guid.NewGuid():N}.db3");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    [Fact]
    public async Task Gets_documents_back_after_reopening_newest_first()
    {
        var older = Document("plano.pdf", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        var newer = Document("fatura.jpg", new DateTimeOffset(2026, 12, 20, 18, 30, 0, TimeSpan.Zero));
        byte[] content = [.. Enumerable.Range(0, 300_000).Select(i => (byte)(i % 251))];

        await using (var database = Open())
        {
            var store = new SqliteDocumentStore(database);
            await store.AddAsync(older, content);
            await store.AddAsync(newer, [7]);
        }

        await using var reopened = Open();
        var documents = new SqliteDocumentStore(reopened);

        Assert.Equal([newer, older], await documents.ListAsync());
        Assert.Equal(content, await documents.ReadContentAsync(older.Id));
    }

    [Fact]
    public async Task Deleting_one_keeps_the_others()
    {
        await using var database = Open();
        var store = new SqliteDocumentStore(database);
        var kept = Document("plano.pdf", DateTimeOffset.UnixEpoch);
        var removed = Document("fatura.jpg", DateTimeOffset.UnixEpoch.AddDays(1));
        await store.AddAsync(kept, [1]);
        await store.AddAsync(removed, [2]);

        await store.DeleteAsync(removed.Id);

        Assert.Equal([kept], await store.ListAsync());
        Assert.Null(await store.ReadContentAsync(removed.Id));
    }

    [Fact]
    public async Task The_content_is_not_readable_in_the_file()
    {
        var marker = "PLANO-DO-DENTISTA-0123456789"u8.ToArray();
        await using (var database = Open())
            await new SqliteDocumentStore(database).AddAsync(Document("plano.txt", DateTimeOffset.UnixEpoch), marker);

        var file = await File.ReadAllBytesAsync(_path);

        Assert.Equal(-1, file.AsSpan().IndexOf(marker));
    }

    private static TreatmentDocument Document(string name, DateTimeOffset addedAt) =>
        new(Guid.NewGuid(), name, "application/octet-stream", 1, addedAt);

    private EncryptedDatabase Open() => new(_path, new FixedKey(Key));

    private sealed class FixedKey(byte[] key) : IDatabaseKeyProvider
    {
        public Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken = default) => Task.FromResult(key);

        public Task ReplaceKeyAsync(byte[] newKey, CancellationToken cancellationToken = default)
        {
            key = newKey;
            return Task.CompletedTask;
        }
    }
}
