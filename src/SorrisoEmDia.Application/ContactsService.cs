namespace SorrisoEmDia.Application;

public sealed class ContactsService(IContactsRepository repository)
{
    public async Task<ContactDetails> LoadAsync(CancellationToken cancellationToken = default) =>
        await repository.LoadAsync(cancellationToken) ?? ContactDetails.Empty;

    public async Task<ContactDetails> SaveAsync(ContactDetails contacts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contacts);

        var normalized = contacts.Normalized();
        await repository.SaveAsync(normalized, cancellationToken);
        return normalized;
    }
}
