using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application.Tests;

public class DocumentServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private readonly InMemoryDocuments _store = new();
    private readonly DocumentService _service;

    public DocumentServiceTests() => _service = new DocumentService(_store, new FixedTime(Now));

    [Fact]
    public async Task Keeps_the_file_with_its_name_type_size_and_time()
    {
        var added = await _service.AddAsync("plano.pdf", "application/pdf", new MemoryStream([1, 2, 3]));

        Assert.Equal(("plano.pdf", "application/pdf", 3L, Now), (added.Name, added.ContentType, added.Size, added.AddedAt));
        Assert.Equal([1, 2, 3], await _service.ReadContentAsync(added.Id));
        Assert.Equal([added], await _service.ListAsync());
    }

    [Fact]
    public async Task Keeps_only_the_file_name_from_a_path()
    {
        var added = await _service.AddAsync("/storage/emulated/0/Download/../fatura.jpg", "image/jpeg", new MemoryStream([1]));

        Assert.Equal("fatura.jpg", added.Name);
    }

    [Fact]
    public async Task Gives_a_name_and_type_when_the_picker_has_none()
    {
        var added = await _service.AddAsync("  ", null, new MemoryStream([1]));

        Assert.Equal(("Documento", "application/octet-stream"), (added.Name, added.ContentType));
    }

    [Fact]
    public async Task An_empty_file_is_refused_and_nothing_is_kept()
    {
        var error = await Assert.ThrowsAsync<DomainException>(() => _service.AddAsync("vazio.pdf", "application/pdf", new MemoryStream()));

        Assert.Equal(DomainError.DocumentEmpty, error.Error);
        Assert.Empty(await _service.ListAsync());
    }

    [Fact]
    public async Task A_file_over_the_limit_is_refused_and_nothing_is_kept()
    {
        var tooLarge = new MemoryStream(new byte[DocumentService.MaxBytes + 1]);

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.AddAsync("grande.pdf", "application/pdf", tooLarge));

        Assert.Equal(DomainError.DocumentTooLarge, error.Error);
        Assert.Empty(await _service.ListAsync());
    }

    [Fact]
    public async Task A_file_at_the_limit_is_kept()
    {
        var added = await _service.AddAsync("limite.pdf", "application/pdf", new MemoryStream(new byte[DocumentService.MaxBytes]));

        Assert.Equal(DocumentService.MaxBytes, added.Size);
    }

    [Fact]
    public async Task Deleting_removes_the_document()
    {
        var added = await _service.AddAsync("plano.pdf", "application/pdf", new MemoryStream([1]));

        await _service.DeleteAsync(added.Id);

        Assert.Empty(await _service.ListAsync());
        Assert.Null(await _service.ReadContentAsync(added.Id));
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryDocuments : IDocumentStore
    {
        private readonly List<(TreatmentDocument Document, byte[] Content)> _rows = [];

        public Task<IReadOnlyList<TreatmentDocument>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TreatmentDocument>>([.. _rows.Select(row => row.Document).OrderByDescending(d => d.AddedAt)]);

        public Task AddAsync(TreatmentDocument document, byte[] content, CancellationToken cancellationToken = default)
        {
            _rows.Add((document, content));
            return Task.CompletedTask;
        }

        public Task<byte[]?> ReadContentAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<byte[]?>(_rows.FirstOrDefault(row => row.Document.Id == id).Content);

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _rows.RemoveAll(row => row.Document.Id == id);
            return Task.CompletedTask;
        }
    }
}
