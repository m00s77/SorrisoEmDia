using SorrisoEmDia.Application;

namespace SorrisoEmDia.Infrastructure.Tests;

public sealed class BackupTests : IDisposable
{
    private const string Password = "dentes-direitos";
    private static readonly byte[] KeyA = [.. Enumerable.Range(1, 32).Select(i => (byte)i)];
    private static readonly byte[] KeyB = [.. Enumerable.Range(101, 32).Select(i => (byte)i)];

    private static readonly ContactDetails Details = new(
        new UserProfile("Ana Silva", "912 345 678", "ana@example.com"),
        new ClinicContact("Clínica Sorriso", "Rua Direita 1, Lisboa", "Dra. Marta", "210 000 000", "geral@clinica.example"));

    private readonly string _oldPhone = Path.Combine(Path.GetTempPath(), $"sorriso-{Guid.NewGuid():N}.db3");
    private readonly string _newPhone = Path.Combine(Path.GetTempPath(), $"sorriso-{Guid.NewGuid():N}.db3");

    public void Dispose()
    {
        foreach (var path in (string[])[_oldPhone, _newPhone])
            if (File.Exists(path)) File.Delete(path);
    }

    [Fact]
    public void The_password_opens_what_it_sealed()
    {
        byte[] content = [1, 2, 3, 4];

        var file = BackupFile.Seal(content, Password, iterations: 100_000);

        Assert.Equal(content, BackupFile.Open(file, Password));
        Assert.Equal(-1, file.AsSpan().IndexOf(content));
    }

    [Fact]
    public void Another_password_does_not_open_it()
    {
        var file = BackupFile.Seal([1, 2, 3], Password, iterations: 100_000);

        Assert.Equal(BackupError.WrongPassword, Assert.Throws<BackupException>(() => BackupFile.Open(file, "outra-palavra")).Error);
    }

    [Fact]
    public void A_changed_byte_is_noticed()
    {
        var file = BackupFile.Seal([1, 2, 3], Password, iterations: 100_000);
        file[^1] ^= 1;

        Assert.Equal(BackupError.WrongPassword, Assert.Throws<BackupException>(() => BackupFile.Open(file, Password)).Error);
    }

    [Fact]
    public void Other_files_are_not_taken_for_a_backup() =>
        Assert.Equal(BackupError.NotABackup, Assert.Throws<BackupException>(() => BackupFile.Open("%PDF-1.7 plano"u8, Password)).Error);

    [Fact]
    public void A_short_password_is_refused() =>
        Assert.Equal(BackupError.WeakPassword, Assert.Throws<BackupException>(() => BackupFile.Seal([1], "1234567")).Error);

    [Fact]
    public async Task A_backup_moves_everything_to_another_phone()
    {
        TreatmentDocument document;
        byte[] backup;
        await using (var database = new EncryptedDatabase(_oldPhone, new FixedKey(KeyA)))
        {
            await new SqliteContactsRepository(database).SaveAsync(Details);
            document = new TreatmentDocument(Guid.NewGuid(), "plano.pdf", "application/pdf", 3, DateTimeOffset.UnixEpoch);
            await new SqliteDocumentStore(database).AddAsync(document, [7, 8, 9]);

            backup = await new BackupService(database).CreateAsync(Password);

            // The database still works after the backup closed it.
            Assert.Equal(Details, await new SqliteContactsRepository(database).LoadAsync());
        }

        var newKeys = new FixedKey(KeyB);
        await using var newPhone = new EncryptedDatabase(_newPhone, newKeys);
        await new BackupService(newPhone).RestoreAsync(backup, Password);

        Assert.Equal(Details, await new SqliteContactsRepository(newPhone).LoadAsync());
        Assert.Equal([document], await new SqliteDocumentStore(newPhone).ListAsync());
        Assert.Equal([7, 8, 9], await new SqliteDocumentStore(newPhone).ReadContentAsync(document.Id));
        Assert.Equal(KeyA, await newKeys.GetOrCreateKeyAsync());
    }

    [Fact]
    public async Task A_wrong_password_changes_nothing()
    {
        byte[] backup;
        await using (var database = new EncryptedDatabase(_oldPhone, new FixedKey(KeyA)))
        {
            await new SqliteContactsRepository(database).SaveAsync(Details);
            backup = await new BackupService(database).CreateAsync(Password);
        }

        var keys = new FixedKey(KeyB);
        await using var newPhone = new EncryptedDatabase(_newPhone, keys);
        await new SqliteContactsRepository(newPhone).SaveAsync(Details with { User = Details.User with { Name = "Rui" } });

        var error = await Assert.ThrowsAsync<BackupException>(() => new BackupService(newPhone).RestoreAsync(backup, "outra-palavra"));

        Assert.Equal(BackupError.WrongPassword, error.Error);
        Assert.Equal("Rui", (await new SqliteContactsRepository(newPhone).LoadAsync())!.User.Name);
        Assert.Equal(KeyB, await keys.GetOrCreateKeyAsync());
    }

    [Theory]
    [InlineData(14)]
    [InlineData(8192)]
    public async Task A_sealed_file_that_is_not_a_database_changes_nothing(int size)
    {
        var keys = new FixedKey(KeyB);
        await using var phone = new EncryptedDatabase(_newPhone, keys);
        await new SqliteContactsRepository(phone).SaveAsync(Details);
        var notADatabase = BackupFile.Seal([.. KeyA, .. new byte[size]], Password, iterations: 100_000);

        var error = await Assert.ThrowsAsync<BackupException>(() => new BackupService(phone).RestoreAsync(notADatabase, Password));

        Assert.Equal(BackupError.NotABackup, error.Error);
        Assert.Equal(Details, await new SqliteContactsRepository(phone).LoadAsync());
        Assert.Equal(KeyB, await keys.GetOrCreateKeyAsync());
    }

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
