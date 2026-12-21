using System.Net;
using System.Text;
using System.Text.Json;
using SorrisoEmDia.Application;
using SorrisoEmDia.Infrastructure.ClinicSearch;

namespace SorrisoEmDia.Infrastructure.Tests;

public class ClinicSearchTests
{
    // Shaped like Nominatim's jsonv2 answer, with made-up data.
    private const string NominatimAnswer = """
        [
          {
            "lat": "41.1200", "lon": "-8.6500",
            "name": "Clínica Dentária Exemplo",
            "display_name": "Clínica Dentária Exemplo, 12, Rua das Flores, Vila Nova de Gaia, Portugal",
            "address": { "road": "Rua das Flores", "house_number": "12", "postcode": "4400-123", "city": "Vila Nova de Gaia" },
            "extratags": { "contact:phone": "+351 220 000 000;+351 910 000 000", "email": "geral@exemplo.pt" }
          },
          {
            "lat": "41.1300", "lon": "-8.6600",
            "name": "Dentista sem rua",
            "display_name": "Dentista sem rua, Canidelo, Vila Nova de Gaia, Portugal",
            "address": { "suburb": "Canidelo" },
            "extratags": {}
          },
          { "display_name": "" }
        ]
        """;

    private const string GoogleAnswer = """
        {
          "places": [
            {
              "displayName": { "text": "Clínica Dentária Exemplo", "languageCode": "pt" },
              "formattedAddress": "R. das Flores 12, 4400-123 Vila Nova de Gaia, Portugal",
              "location": { "latitude": 41.12, "longitude": -8.65 },
              "nationalPhoneNumber": "220 000 000",
              "websiteUri": "https://exemplo.pt/"
            }
          ]
        }
        """;

    [Fact]
    public async Task OpenStreetMap_asks_nominatim_and_reads_name_address_and_contacts()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, NominatimAnswer);
        var search = new OpenStreetMapClinicSearch(new HttpClient(handler));

        var results = await search.SearchAsync("  clínica exemplo ");

        Assert.StartsWith(OpenStreetMapClinicSearch.Endpoint, handler.Request!.RequestUri!.ToString());
        Assert.Contains("q=cl%C3%ADnica%20exemplo", handler.Request.RequestUri.Query);
        Assert.Contains("extratags=1", handler.Request.RequestUri.Query);

        Assert.Equal(2, results.Count);
        Assert.Equal(
            new ClinicSuggestion(
                "Clínica Dentária Exemplo",
                "Rua das Flores 12, 4400-123 Vila Nova de Gaia",
                "+351 220 000 000",
                "geral@exemplo.pt",
                null,
                41.12,
                -8.65,
                ClinicSource.OpenStreetMap),
            results[0]);

        // Without a street, the whole place name stands in for the address. Phone and email stay empty.
        Assert.Equal("Dentista sem rua, Canidelo, Vila Nova de Gaia, Portugal", results[1].Address);
        Assert.Null(results[1].Phone);
        Assert.Null(results[1].Email);
    }

    [Fact]
    public async Task Google_sends_the_key_and_field_mask_and_reads_the_phone()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, GoogleAnswer);
        var search = new GooglePlacesClinicSearch(new HttpClient(handler), new GooglePlacesOptions("test-key", "pt.sorrisoemdia.app", "AB12"));

        var result = Assert.Single(await search.SearchAsync("clínica exemplo"));

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("test-key", Header("X-Goog-Api-Key"));
        Assert.Equal("pt.sorrisoemdia.app", Header("X-Android-Package"));
        Assert.Equal("AB12", Header("X-Android-Cert"));
        Assert.Contains("places.nationalPhoneNumber", Header("X-Goog-FieldMask"));
        using (var body = JsonDocument.Parse(handler.Body!))
        {
            Assert.Equal("clínica exemplo", body.RootElement.GetProperty("textQuery").GetString());
            Assert.Equal("PT", body.RootElement.GetProperty("regionCode").GetString());
        }

        Assert.Equal("220 000 000", result.Phone);
        Assert.Null(result.Email);
        Assert.Equal(41.12, result.Latitude);
        Assert.Equal(ClinicSource.GooglePlaces, result.Source);

        string Header(string name) => Assert.Single(handler.Request.Headers.GetValues(name));
    }

    [Fact]
    public async Task When_google_refuses_the_search_falls_back_to_openstreetmap()
    {
        var google = new GooglePlacesClinicSearch(
            new HttpClient(new FakeHandler(HttpStatusCode.TooManyRequests, "{}")),
            new GooglePlacesOptions("test-key", null, null));
        var openStreetMap = new OpenStreetMapClinicSearch(new HttpClient(new FakeHandler(HttpStatusCode.OK, NominatimAnswer)));

        var results = await new FallbackClinicSearch(google, openStreetMap).SearchAsync("clínica exemplo");

        Assert.All(results, result => Assert.Equal(ClinicSource.OpenStreetMap, result.Source));
        Assert.NotEmpty(results);
    }

    [Fact]
    public async Task Blank_text_asks_nothing()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, NominatimAnswer);

        Assert.Empty(await new OpenStreetMapClinicSearch(new HttpClient(handler)).SearchAsync("   "));
        Assert.Null(handler.Request);
    }

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
