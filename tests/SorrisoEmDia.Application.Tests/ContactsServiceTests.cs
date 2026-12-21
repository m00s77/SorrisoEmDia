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
            new UserProfile("  Ana Silva ", "   ", " ana@example.com "),
            new ClinicContact("Clínica Sorriso", null, " Dra. Marta ", "210 000 000", "")));

        var loaded = await _service.LoadAsync();

        Assert.Equal(new UserProfile("Ana Silva", null, "ana@example.com"), loaded.User);
        Assert.Equal(new ClinicContact("Clínica Sorriso", null, "Dra. Marta", "210 000 000", null), loaded.Clinic);
    }

    [Fact]
    public async Task Keeps_the_clinic_position_only_when_both_halves_are_there()
    {
        var clinic = new ClinicContact("Clínica", "Rua 1", null, null, null, 41.1, -8.6);

        var whole = await _service.SaveAsync(new ContactDetails(ContactDetails.Empty.User, clinic));
        var half = await _service.SaveAsync(new ContactDetails(ContactDetails.Empty.User, clinic with { Longitude = null }));

        Assert.Equal((41.1, -8.6), (whole.Clinic.Latitude, whole.Clinic.Longitude));
        Assert.Null(half.Clinic.Latitude);
        Assert.Null(half.Clinic.Longitude);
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
