namespace SorrisoEmDia.Infrastructure;

/// <summary>Gives the database key. On the phone it lives in the Android Keystore, never in a file.</summary>
public interface IDatabaseKeyProvider
{
    /// <returns>A 32-byte key, created on first use.</returns>
    Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken = default);

    /// <summary>Keeps another key from now on: the one of a restored backup.</summary>
    Task ReplaceKeyAsync(byte[] key, CancellationToken cancellationToken = default);
}
