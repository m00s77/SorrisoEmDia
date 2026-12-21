using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace SorrisoEmDia.Infrastructure;

public enum BackupError
{
    /// <summary>Fewer than <see cref="BackupFile.MinPasswordLength"/> characters.</summary>
    WeakPassword,
    /// <summary>The file is not a Sorriso em Dia backup, or it was damaged.</summary>
    NotABackup,
    /// <summary>Written by a newer version of the app.</summary>
    NewerVersion,
    /// <summary>The password does not open it (or the file was changed).</summary>
    WrongPassword,
}

public sealed class BackupException(BackupError error) : Exception($"Backup error: {error}.")
{
    public BackupError Error { get; } = error;
}

/// <summary>
/// The backup file: everything the app keeps, sealed with a password the user chooses.
/// Layout: "SORRISO-BACKUP" magic, format version, PBKDF2 iterations, salt, nonce, AES-GCM tag, ciphertext.
/// The header is authenticated too, so no byte of the file can change unnoticed.
/// </summary>
public static class BackupFile
{
    public const int MinPasswordLength = 8;

    /// <summary>OWASP's figure for PBKDF2-HMAC-SHA256 in 2023: about a second on a modest phone.</summary>
    internal const int DefaultIterations = 600_000;

    private const byte Version = 1;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private static readonly byte[] Magic = "SORRISO-BACKUP"u8.ToArray();
    private static readonly int HeaderSize = Magic.Length + 1 + 4 + SaltSize + NonceSize;

    public static byte[] Seal(ReadOnlySpan<byte> content, string password, int iterations = DefaultIterations)
    {
        EnsureStrong(password);

        var file = new byte[HeaderSize + TagSize + content.Length];
        var header = file.AsSpan(0, HeaderSize);
        Magic.CopyTo(header);
        header[Magic.Length] = Version;
        BinaryPrimitives.WriteInt32LittleEndian(header[(Magic.Length + 1)..], iterations);
        var salt = header.Slice(Magic.Length + 5, SaltSize);
        var nonce = header.Slice(Magic.Length + 5 + SaltSize, NonceSize);
        RandomNumberGenerator.Fill(salt);
        RandomNumberGenerator.Fill(nonce);

        var key = DeriveKey(password, salt, iterations);
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, content, file.AsSpan(HeaderSize + TagSize), file.AsSpan(HeaderSize, TagSize), header);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        return file;
    }

    public static byte[] Open(ReadOnlySpan<byte> file, string password)
    {
        if (file.Length < HeaderSize + TagSize || !file[..Magic.Length].SequenceEqual(Magic))
            throw new BackupException(BackupError.NotABackup);
        if (file[Magic.Length] > Version) throw new BackupException(BackupError.NewerVersion);
        if (file[Magic.Length] != Version) throw new BackupException(BackupError.NotABackup);

        var header = file[..HeaderSize];
        var iterations = BinaryPrimitives.ReadInt32LittleEndian(header[(Magic.Length + 1)..]);
        if (iterations is < 100_000 or > 10_000_000) throw new BackupException(BackupError.NotABackup);
        var salt = header.Slice(Magic.Length + 5, SaltSize);
        var nonce = header.Slice(Magic.Length + 5 + SaltSize, NonceSize);

        var content = new byte[file.Length - HeaderSize - TagSize];
        var key = DeriveKey(password ?? string.Empty, salt, iterations);
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, file[(HeaderSize + TagSize)..], file.Slice(HeaderSize, TagSize), content, header);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new BackupException(BackupError.WrongPassword);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        return content;
    }

    public static void EnsureStrong(string? password)
    {
        if (password is null || password.Length < MinPasswordLength) throw new BackupException(BackupError.WeakPassword);
    }

    private static byte[] DeriveKey(string password, ReadOnlySpan<byte> salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, 32);
}

/// <summary>
/// Makes and restores backups. A backup holds the encrypted database file as it is, documents included,
/// with the key that opens it; the password protects both. Nothing is mapped, so nothing is left out.
/// </summary>
public sealed class BackupService(EncryptedDatabase database)
{
    private const int DatabaseKeySize = 32;

    public async Task<byte[]> CreateAsync(string password, CancellationToken cancellationToken = default)
    {
        BackupFile.EnsureStrong(password);
        var (key, file) = await database.ExportAsync(cancellationToken);
        return await Task.Run(() => BackupFile.Seal([.. key, .. file], password), cancellationToken);
    }

    /// <summary>Replaces everything on this phone with the backup. Nothing changes if the backup cannot be opened.</summary>
    public async Task RestoreAsync(byte[] backup, string password, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(backup);
        var content = await Task.Run(() => BackupFile.Open(backup, password), cancellationToken);
        if (content.Length <= DatabaseKeySize) throw new BackupException(BackupError.NotABackup);

        try
        {
            await database.ImportAsync(content[..DatabaseKeySize], content[DatabaseKeySize..], cancellationToken);
        }
        catch (UnreadableDatabaseException)
        {
            throw new BackupException(BackupError.NotABackup);
        }
    }
}
