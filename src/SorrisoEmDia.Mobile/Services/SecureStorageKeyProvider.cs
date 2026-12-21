using System.Security.Cryptography;
using Microsoft.Maui.Storage;
using SorrisoEmDia.Infrastructure;

namespace SorrisoEmDia.Mobile.Services;

/// <summary>
/// On Android, SecureStorage encrypts values with a key that never leaves the Android Keystore.
/// The database key is created once, at random, and never shown or exported.
/// </summary>
public sealed class SecureStorageKeyProvider(ISecureStorage storage) : IDatabaseKeyProvider
{
    private const string KeyName = "database-key-v1";

    public async Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken = default)
    {
        if (await storage.GetAsync(KeyName) is { Length: > 0 } saved) return Convert.FromBase64String(saved);

        var key = RandomNumberGenerator.GetBytes(32);
        await storage.SetAsync(KeyName, Convert.ToBase64String(key));
        return key;
    }

    public Task ReplaceKeyAsync(byte[] key, CancellationToken cancellationToken = default) =>
        storage.SetAsync(KeyName, Convert.ToBase64String(key));
}
