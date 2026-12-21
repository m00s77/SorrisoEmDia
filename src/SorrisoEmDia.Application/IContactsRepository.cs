namespace SorrisoEmDia.Application;

/// <summary>The user's details and the clinic's. Saving replaces them whole.</summary>
public interface IContactsRepository
{
    /// <returns>Null until the user saves them for the first time.</returns>
    Task<ContactDetails?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(ContactDetails contacts, CancellationToken cancellationToken = default);
}
