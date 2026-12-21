using System.Text;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Infrastructure.Tests;

public sealed class SqliteTreatmentRepositoryTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"sorriso-{Guid.NewGuid():N}.db3");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
        if (File.Exists(_path + ".unreadable")) File.Delete(_path + ".unreadable");
    }

    [Fact]
    public async Task Has_nothing_before_the_setup()
    {
        await using var database = Open(KeyA);

        Assert.Null(await new SqliteTreatmentRepository(database).LoadAsync());
        Assert.Null(await new SqliteContactsRepository(database).LoadAsync());
    }

    [Fact]
    public async Task Gets_back_the_last_saved_treatment_after_reopening()
    {
        var plan = new AlignerChangePlan(new DateOnly(2026, 12, 19), 14, new Supply(5));
        var treatment = Treatment.ForClearAligners(plan);

        await using (var database = Open(KeyA))
        {
            var repository = new SqliteTreatmentRepository(database);
            await repository.SaveAsync(treatment);
            plan.Complete(new DateOnly(2027, 1, 2));
            await repository.SaveAsync(treatment);
        }

        await using var reopened = Open(KeyA);
        var loaded = await new SqliteTreatmentRepository(reopened).LoadAsync();

        Assert.NotNull(loaded);
        Assert.Equal(TreatmentJsonTests.Snapshot(treatment), TreatmentJsonTests.Snapshot(loaded));
    }

    [Fact]
    public async Task The_file_is_encrypted_and_needs_the_right_key()
    {
        await using (var database = Open(KeyA))
        {
            await new SqliteTreatmentRepository(database).SaveAsync(
                Treatment.ForClearAligners(new AlignerChangePlan(new DateOnly(2026, 12, 19), 14, new Supply(5))));
            await new SqliteContactsRepository(database).SaveAsync(Details);
        }

        var header = Encoding.ASCII.GetString(File.ReadAllBytes(_path), 0, 15);
        Assert.NotEqual("SQLite format 3", header);

        Assert.DoesNotContain("Ana Silva", Encoding.UTF8.GetString(File.ReadAllBytes(_path)));

        await using var wrongKey = Open(KeyB);
        await Assert.ThrowsAsync<UnreadableDatabaseException>(() => new SqliteTreatmentRepository(wrongKey).LoadAsync());
    }

    [Fact]
    public async Task An_unreadable_file_can_be_set_aside_to_start_again()
    {
        await using (var database = Open(KeyA))
            await new SqliteContactsRepository(database).SaveAsync(Details);

        await using var wrongKey = Open(KeyB);
        await Assert.ThrowsAsync<UnreadableDatabaseException>(() => new SqliteContactsRepository(wrongKey).LoadAsync());

        await wrongKey.SetAsideAsync();

        Assert.Null(await new SqliteContactsRepository(wrongKey).LoadAsync());
        Assert.True(File.Exists(_path + ".unreadable"));
    }

    /// <summary>
    /// The fixture was written by SQLitePCLRaw.bundle_e_sqlcipher 2.1.11, the library used before SQLite3 Multiple Ciphers,
    /// with the key KeyA. Phones that already have data must keep opening it.
    /// </summary>
    [Fact]
    public async Task Opens_a_file_written_by_the_previous_sqlcipher_library()
    {
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "sqlcipher4-written-by-e_sqlcipher.db3"), _path);

        await using var database = Open(KeyA);

        Assert.Equal("{\"version\":1}", await database.ReadAsync(EncryptedDatabase.TreatmentTable, CancellationToken.None));
    }

    [Fact]
    public async Task Contacts_are_kept_apart_from_the_treatment()
    {
        await using (var database = Open(KeyA))
        {
            await new SqliteContactsRepository(database).SaveAsync(Details);
        }

        await using var reopened = Open(KeyA);

        Assert.Equal(Details, await new SqliteContactsRepository(reopened).LoadAsync());
        Assert.Null(await new SqliteTreatmentRepository(reopened).LoadAsync());
    }

    private static readonly ContactDetails Details = new(
        new UserProfile("Ana Silva", "912 345 678", "ana@example.com"),
        new ClinicContact("Clínica Sorriso", "Rua Direita 1, Lisboa", "Dra. Marta", "210 000 000", "geral@clinica.example"));

    private static readonly byte[] KeyA = [.. Enumerable.Range(1, 32).Select(i => (byte)i)];
    private static readonly byte[] KeyB = [.. Enumerable.Range(101, 32).Select(i => (byte)i)];

    private EncryptedDatabase Open(byte[] key) => new(_path, new FixedKey(key));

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
