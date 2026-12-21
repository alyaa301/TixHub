using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace TixHub.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ApiConventionTests(TixHubApiFactory factory)
{
    [Fact]
    public async Task A_malformed_request_body_is_a_400_not_a_500()
    {
        var customer = await TestData.CreateCustomerAsync(factory);
        var body = new StringContent("""{ "eventId": "not-a-guid", "seatIds": [""] }""", Encoding.UTF8, "application/json");

        var response = await customer.PostAsync("/api/booking/orders", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Invalid request", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Times_read_from_the_database_are_returned_as_UTC()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var customer = await TestData.CreateCustomerAsync(factory);
        var reserved = await customer.PostAsJsonAsync("/api/booking/orders", new { eventId, seatIds = new[] { seats[0] } });
        var orderId = (await reserved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetGuid();

        var order = await customer.GetFromJsonAsync<JsonElement>($"/api/booking/orders/{orderId}");
        var details = await customer.GetFromJsonAsync<JsonElement>($"/api/catalog/events/{eventId}");

        Assert.EndsWith("Z", order.GetProperty("expiresAtUtc").GetString());
        Assert.EndsWith("Z", details.GetProperty("startsAtUtc").GetString());
    }
}