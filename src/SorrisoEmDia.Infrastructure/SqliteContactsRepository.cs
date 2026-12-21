using SorrisoEmDia.Application;

namespace SorrisoEmDia.Infrastructure;

/// <summary>Keeps the user's and the clinic's details apart from the treatment, in the same encrypted database.</summary>
public sealed class SqliteContactsRepository(EncryptedDatabase database) : IContactsRepository
{
    public async Task<ContactDetails?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var json = await database.ReadAsync(EncryptedDatabase.ContactsTable, cancellationToken);
        return json is null ? null : ContactsJson.Read(json);
    }

    public Task SaveAsync(ContactDetails contacts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        return database.WriteAsync(EncryptedDatabase.ContactsTable, ContactsJson.Write(contacts), cancellationToken);
    }
}
