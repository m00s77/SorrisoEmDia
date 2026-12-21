namespace SorrisoEmDia.Application.Tests;

public class ContactsServiceTests
{
    private readonly InMemoryContacts _repository = new();
    private readonly ContactsService _service;

    public ContactsServiceTests() => _service = new ContactsService(_repository);

    [Fact]
    public async Task Starts_empty() => Assert.Equal(ContactDetails.Empty, await _service.LoadAsync());

    [Fact]
    public async Task Saves_trimmed_fields_and_blank_ones_as_missing()
    {
        await _service.SaveAsync(new ContactDetails(
            new UserProfile("  Ana Silva ", "   "),
            new ClinicContact("Clínica Sorriso", null, " Dra. Marta ", "210 000 000", "")));

        var loaded = await _service.LoadAsync();

        Assert.Equal(new UserProfile("Ana Silva", null), loaded.User);
        Assert.Equal(new ClinicContact("Clínica Sorriso", null, "Dra. Marta", "210 000 000", null), loaded.Clinic);
    }

    private sealed class InMemoryContacts : IContactsRepository
    {
        private ContactDetails? _saved;

        public Task<ContactDetails?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(_saved);

        public Task SaveAsync(ContactDetails contacts, CancellationToken cancellationToken = default)
        {
            _saved = contacts;
            return Task.CompletedTask;
        }
    }
}
