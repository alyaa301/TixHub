using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TixHub.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class EventDiscoveryTests(TixHubApiFactory factory)
{
    [Fact]
    public async Task Draft_events_never_appear_in_the_customer_list()
    {
        var organizer = await TestData.CreateOrganizerAsync(factory);
        var venueId = await TestData.CreateVenueWithSeatsAsync(organizer);
        var city = $"City-{Guid.NewGuid():N}";

        var publishedId = await TestData.CreateEventAsync(organizer, venueId, city);
        await TestData.PublishAsync(organizer, publishedId);
        await TestData.CreateEventAsync(organizer, venueId, city);

        var customer = factory.CreateClient();
        var list = await customer.GetFromJsonAsync<JsonElement>($"/api/catalog/events?city={city}");

        var listedIds = list.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("eventId").GetGuid())
            .ToList();

        Assert.Equal([publishedId], listedIds);
    }

    [Fact]
    public async Task A_draft_event_is_not_found_by_customers()
    {
        var organizer = await TestData.CreateOrganizerAsync(factory);
        var venueId = await TestData.CreateVenueWithSeatsAsync(organizer);
        var draftId = await TestData.CreateEventAsync(organizer, venueId, "Cairo");

        var customer = factory.CreateClient();

        var details = await customer.GetAsync($"/api/catalog/events/{draftId}");
        var seatMap = await customer.GetAsync($"/api/catalog/events/{draftId}/seats");

        Assert.Equal(HttpStatusCode.NotFound, details.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, seatMap.StatusCode);
    }

    [Fact]
    public async Task A_page_holds_at_most_50_events()
    {
        var customer = factory.CreateClient();

        var list = await customer.GetFromJsonAsync<JsonElement>("/api/catalog/events?pageSize=1000");

        Assert.Equal(50, list.GetProperty("pageSize").GetInt32());
    }
}