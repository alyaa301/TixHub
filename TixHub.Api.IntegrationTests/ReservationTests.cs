using System.Collections;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TixHub.Api.IntegrationTests;

[Collection(ApiCollection.Name)]

public sealed class ReservationTests(TixHubApiFactory factory)
{
    private static Task<HttpResponseMessage> ReserveAsync(HttpClient customer, Guid eventId, params Guid[] seatIds) =>
        customer.PostAsJsonAsync("/api/booking/orders", new { eventId, seatIds });

    private static async Task<Guid> ReserveOrderIdAsync(HttpClient customer, Guid eventId, params Guid[] seatIds)
    {
        var response = await ReserveAsync(customer, eventId, seatIds);
        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return order.GetProperty("orderId").GetGuid();
    }

    private async Task<JsonElement> SeatMapAsync(Guid eventId) =>
        await factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/catalog/events/{eventId}/seats");

    [Fact]
    public async Task A_customer_reserves_seats_for_10_minutes_at_the_current_price()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var customer = await TestData.CreateCustomerAsync(factory);

        var response = await ReserveAsync(customer, eventId, seats[0], seats[1]);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PendingPayment", order.GetProperty("status").GetString());
        Assert.Equal(200m, order.GetProperty("total").GetDecimal());
        Assert.InRange(order.GetProperty("secondsLeft").GetInt32(), 595, 600);
    }

    [Fact]
    public async Task A_reserved_seat_cannot_be_reserved_by_anyone_else_and_nothing_is_reserved()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var first = await TestData.CreateCustomerAsync(factory);
        var second = await TestData.CreateCustomerAsync(factory);
        (await ReserveAsync(first, eventId, seats[0])).EnsureSuccessStatusCode();

        var response = await ReserveAsync(second, eventId, seats[0], seats[1]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var unavailable = problem.GetProperty("unavailableSeats").EnumerateArray()
            .Select(s => s.GetProperty("seatId").GetGuid()).ToList();
        Assert.Equal([seats[0]], unavailable);

        var stillFree = await ReserveAsync(second, eventId, seats[1]);
        Assert.Equal(HttpStatusCode.Created, stillFree.StatusCode);
    }

    [Fact]
    public async Task Exactly_one_of_100_customers_gets_the_same_seat()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var customers = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => TestData.CreateCustomerAsync(factory)));

        var responses = await Task.WhenAll(customers.Select(c => ReserveAsync(c, eventId, seats[0])));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(99, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task A_customer_holds_at_most_6_seats_even_with_parallel_requests()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var customer = await TestData.CreateCustomerAsync(factory);

        var responses = await Task.WhenAll(
            ReserveAsync(customer, eventId, seats[0], seats[1], seats[2]),
            ReserveAsync(customer, eventId, seats[3], seats[4], seats[5]),
            ReserveAsync(customer, eventId, seats[6], seats[7], seats[8]));

        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Reserving_needs_an_event_on_sale_and_seats_of_that_event()
    {
        var (eventId, _) = await TestData.CreateEventOnSaleAsync(factory);
        var customer = await TestData.CreateCustomerAsync(factory);

        var unknownSeat = await ReserveAsync(customer, eventId, Guid.NewGuid());
        var unknownEvent = await ReserveAsync(customer, Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, unknownSeat.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownEvent.StatusCode);
    }

    [Fact]
    public async Task Signed_out_users_cannot_reserve()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);

        var response = await ReserveAsync(factory.CreateClient(), eventId, seats[0]);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_customer_sees_and_releases_only_their_own_reservation()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var owner = await TestData.CreateCustomerAsync(factory);
        var stranger = await TestData.CreateCustomerAsync(factory);
        var orderId = await ReserveOrderIdAsync(owner, eventId, seats[0]);

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/booking/orders/{orderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/booking/orders/{orderId}/release", null)).StatusCode);

        var released = await owner.PostAsync($"/api/booking/orders/{orderId}/release", null);
        Assert.Equal(HttpStatusCode.NoContent, released.StatusCode);

        var order = await owner.GetFromJsonAsync<JsonElement>($"/api/booking/orders/{orderId}");
        Assert.Equal("Expired", order.GetProperty("status").GetString());
        Assert.Equal(0, order.GetProperty("secondsLeft").GetInt32());

        Assert.Equal(HttpStatusCode.Created, (await ReserveAsync(stranger, eventId, seats[0])).StatusCode);
    }

    [Fact]
    public async Task The_seat_map_shows_reserved_seats_as_taken()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var customer = await TestData.CreateCustomerAsync(factory);
        await ReserveOrderIdAsync(customer, eventId, seats[0], seats[1]);

        var map = await SeatMapAsync(eventId);

        Assert.Equal(8, map.GetProperty("availableSeats").GetInt32());
        var takenOnMap = map.GetProperty("sections").EnumerateArray()
            .SelectMany(section => section.GetProperty("rows").EnumerateArray())
            .SelectMany(row => row.GetProperty("seats").EnumerateArray())
            .Where(seat => !seat.GetProperty("available").GetBoolean())
            .Select(seat => seat.GetProperty("seatId").GetGuid())
            .Order()
            .ToList();
        Assert.Equal(new[] { seats[0], seats[1] }.Order(), takenOnMap);
    }

    [Fact]
    public async Task An_ended_reservation_expires_by_itself_and_its_seats_go_back_on_sale()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var customer = await TestData.CreateCustomerAsync(factory);
        var orderId = await ReserveOrderIdAsync(customer, eventId, seats[0]);

        await TestData.EndReservationNowAsync(factory, orderId);

        var status = "";
        for (var attempt = 0; attempt < 20 && status != "Expired"; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            var order = await customer.GetFromJsonAsync<JsonElement>($"/api/booking/orders/{orderId}");
            status = order.GetProperty("status").GetString()!;
        }

        Assert.Equal("Expired", status);
        Assert.Equal(10, (await SeatMapAsync(eventId)).GetProperty("availableSeats").GetInt32());
    }

    [Fact]
    public async Task A_seat_whose_reservation_just_ended_can_be_reserved_at_once()
    {
        var (eventId, seats) = await TestData.CreateEventOnSaleAsync(factory);
        var first = await TestData.CreateCustomerAsync(factory);
        var second = await TestData.CreateCustomerAsync(factory);
        var orderId = await ReserveOrderIdAsync(first, eventId, seats[0]);

        await TestData.EndReservationNowAsync(factory, orderId);

        Assert.Equal(10, (await SeatMapAsync(eventId)).GetProperty("availableSeats").GetInt32());
        Assert.Equal(HttpStatusCode.Created, (await ReserveAsync(second, eventId, seats[0])).StatusCode);
    }
}