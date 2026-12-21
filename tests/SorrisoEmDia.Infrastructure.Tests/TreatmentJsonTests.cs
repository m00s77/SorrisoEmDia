using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Infrastructure.Tests;

public class TreatmentJsonTests
{
    private static readonly DateOnly Start = new(2026, 12, 19);

    [Fact]
    public void A_treatment_survives_the_round_trip()
    {
        var aligners = new AlignerChangePlan(Start, 14, new Supply(4, alertAt: 1), currentNumber: 3, totalAligners: 20);
        aligners.Complete(Start.AddDays(13));
        var visits = new AppointmentPlan(Start, 42);
        visits.Book(new DateTime(2027, 1, 30, 15, 0, 0));
        var treatment = Treatment.ForClearAligners(aligners, visits);

        var restored = TreatmentJson.Read(TreatmentJson.Write(treatment));

        Assert.Equal(Snapshot(treatment), Snapshot(restored));
    }

    [Fact]
    public void Elastics_survive_the_round_trip_in_version_2()
    {
        var treatment = Treatment.ForFixedBraces(new AppointmentPlan(Start, 42));
        var elastics = new ElasticsPlan(Start, changesPerDay: 4, perChange: 2, stock: 100);
        elastics.NextLevel(Start.AddDays(1), bags: 2, perBag: 50);
        elastics.Pause(Start.AddDays(2), Start.AddDays(9));
        treatment.StartElastics(elastics);

        var json = TreatmentJson.Write(treatment);
        var restored = TreatmentJson.Read(json);

        Assert.Contains("\"Version\":2", json);
        Assert.Equal(elastics.ToSnapshot(), restored.Elastics?.ToSnapshot());
    }

    [Fact]
    public void Without_elastics_it_is_still_version_1_and_old_documents_read() =>
        Assert.Contains("\"Version\":1", TreatmentJson.Write(Treatment.ForFixedBraces(new AppointmentPlan(Start, 42))));

    [Fact]
    public void Stores_readable_names_instead_of_numbers() =>
        Assert.Contains("\"ClearAligners\"", TreatmentJson.Write(Treatment.ForClearAligners(new AlignerChangePlan(Start, 14, new Supply(1)))));

    [Theory]
    [InlineData("{\"Version\":3,\"Treatment\":{\"Kind\":\"ClearAligners\"}}")]
    [InlineData("{\"Version\":1,\"Treatment\":null}")]
    [InlineData("null")]
    public void Refuses_data_it_does_not_understand(string json) =>
        Assert.Equal(DomainError.InvalidSnapshot, Assert.Throws<DomainException>(() => TreatmentJson.Read(json)).Error);

    // Records compare their lists by reference, so the history is compared as text.
    internal static string Snapshot(Treatment treatment) => TreatmentJson.Write(treatment);

    [Fact]
    public void Contacts_saved_before_the_email_field_still_read()
    {
        const string json = """
            {"Version":1,"Details":{"User":{"Name":"Ana","Phone":"912345678"},
             "Clinic":{"ClinicName":null,"Address":null,"DentistName":"Dra. Marta","Phone":null,"Email":null}}}
            """;

        var contacts = ContactsJson.Read(json);

        Assert.Equal(new Application.UserProfile("Ana", "912345678", null), contacts.User);
        Assert.Equal("Dra. Marta", contacts.Clinic.DentistName);
    }
}
