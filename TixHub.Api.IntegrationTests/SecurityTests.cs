using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Data.SqlClient;

namespace TixHub.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class SecurityTests(TixHubApiFactory factory)
{
    [Theory]
    [InlineData("GET", "/api/catalog/venues/{venue}", null)]
    [InlineData("PUT", "/api/catalog/venues/{venue}/layout", """{ "sections": [ { "name": "A", "rows": [ { "name": "1", "seats": 5 } ] } ] }""")]
    [InlineData("POST", "/api/catalog/events", """{ "venueId": "{venue}", "title": "X", "category": "Music", "city": "Cairo", "startsAt": "2030-03-01T20:00:00Z", "endsAt": "2030-03-01T23:00:00Z" }""")]
    [InlineData("PUT", "/api/catalog/events/{event}", """{ "title": "X", "category": "Music", "city": "Cairo", "startsAt": "2030-03-01T20:00:00Z", "endsAt": "2030-03-01T23:00:00Z" }""")]
    [InlineData("PUT", "/api/catalog/events/{event}/ticket-categories", """{ "categories": [ { "name": "All", "price": 100, "covers": [ { "section": "A" } ] } ] }""")]
    [InlineData("POST", "/api/catalog/events/{event}/publish", """{ "salesOpenAt": "2030-01-01T00:00:00Z" }""")]
    [InlineData("POST", "/api/catalog/events/{event}/gate-staff", """{ "email": "gate@test.com" }""")]
    public async Task An_organizer_cannot_read_or_change_another_organizers_venue_or_event(
        string method, string url, string? body)
    {
        var owner = await TestData.CreateOrganizerAsync(factory);
        var venueId = await TestData.CreateVenueWithSeatsAsync(owner);
        var eventId = await TestData.CreateEventAsync(owner, venueId, "Cairo");
        var intruder = await TestData.CreateOrganizerAsync(factory);

        var request = new HttpRequestMessage(new HttpMethod(method), Fill(url, venueId, eventId));
        if (body is not null)
        {
            request.Content = new StringContent(Fill(body, venueId, eventId), Encoding.UTF8, "application/json");
        }

        var response = await intruder.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_customer_cannot_use_organizer_endpoints()
    {
        var customer = await TestData.CreateCustomerAsync(factory);

        var response = await customer.PostAsJsonAsync("/api/catalog/venues",
            new { name = "Hall", address = "Street", capacity = 10 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Only_an_administrator_can_grant_roles()
    {
        var organizer = await TestData.CreateOrganizerAsync(factory);
        var me = await organizer.GetFromJsonAsync<MeResponse>("/api/identity/me");

        var response = await organizer.PostAsJsonAsync($"/api/identity/users/{me!.UserId}/roles",
            new { role = "Administrator" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/identity/me")]
    [InlineData("/api/catalog/venues/00000000-0000-0000-0000-000000000001")]
    public async Task Signed_out_users_are_rejected(string url)
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Passwords_are_never_stored_in_readable_form()
    {
        var email = $"secret-{Guid.NewGuid():N}@test.com";
        const string password = "MyS3cret!Pass";
        var register = await factory.CreateClient().PostAsJsonAsync("/api/identity/register", new { email, password });
        register.EnsureSuccessStatusCode();

        await using var connection = new SqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT PasswordHash FROM [identity].[Users] WHERE Email = @email", connection);
        command.Parameters.AddWithValue("@email", email);
        var stored = (string?)await command.ExecuteScalarAsync();

        Assert.NotNull(stored);
        Assert.DoesNotContain(password, stored);
    }

    private static string Fill(string text, Guid venueId, Guid eventId) =>
        text.Replace("{venue}", venueId.ToString()).Replace("{event}", eventId.ToString());

    private sealed record MeResponse(Guid UserId);
}