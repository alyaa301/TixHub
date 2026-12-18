using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TixHub.Api.IntegrationTests;

internal static class TestData
{
    private const string Password = "Pass123!";

    public static async Task<HttpClient> CreateOrganizerAsync(TixHubApiFactory factory)
    {
        var email = $"organizer-{Guid.NewGuid():N}@test.com";
        var client = factory.CreateClient();

        var registered = await PostAsync(client, "/api/identity/register", new { email, password = Password });
        var userId = registered.GetProperty("userId").GetGuid();

        var admin = await LoginAsync(factory, "admin@tixhub.local", "Admin123!");
        var grant = await admin.PostAsJsonAsync($"/api/identity/users/{userId}/roles", new { role = "Organizer" });
        grant.EnsureSuccessStatusCode();

        return await LoginAsync(factory, email, Password);
    }
    public static async Task<HttpClient> CreateCustomerAsync(TixHubApiFactory factory)
    {
        var email = $"customer-{Guid.NewGuid():N}@test.com";
        await PostAsync(factory.CreateClient(), "/api/identity/register", new { email, password = Password });

        return await LoginAsync(factory, email, Password);
    }

    public static async Task<Guid> CreateVenueWithSeatsAsync(HttpClient organizer)
    {
        var venue = await PostAsync(organizer, "/api/catalog/venues",
            new { name = "Test Hall", address = "Test Street", capacity = 10 });
        var venueId = venue.GetProperty("venueId").GetGuid();

        var layout = await organizer.PutAsJsonAsync($"/api/catalog/venues/{venueId}/layout",
            new { sections = new[] { new { name = "A", rows = new[] { new { name = "1", seats = 10 } } } } });
        layout.EnsureSuccessStatusCode();

        return venueId;
    }

    public static async Task<Guid> CreateEventAsync(HttpClient organizer, Guid venueId, string city)
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(30);

        var created = await PostAsync(organizer, "/api/catalog/events", new
        {
            venueId,
            title = "Test Concert",
            description = "Integration test",
            category = "Music",
            city,
            startsAt,
            endsAt = startsAt.AddHours(3)
        });

        return created.GetProperty("eventId").GetGuid();
    }

    public static async Task PublishAsync(HttpClient organizer, Guid eventId)
    {
        var categories = await organizer.PutAsJsonAsync($"/api/catalog/events/{eventId}/ticket-categories",
            new { categories = new[] { new { name = "Regular", price = 100m, covers = new[] { new { section = "A" } } } } });
        categories.EnsureSuccessStatusCode();

        await PostAsync(organizer, $"/api/catalog/events/{eventId}/publish",
            new { salesOpenAt = DateTimeOffset.UtcNow.AddDays(10) });
    }

    private static async Task<HttpClient> LoginAsync(TixHubApiFactory factory, string email, string password)
    {
        var client = factory.CreateClient();
        var login = await PostAsync(client, "/api/identity/login", new { email, password });

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());

        return client;
    }

    private static async Task<JsonElement> PostAsync(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}