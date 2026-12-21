using TixHub.Modules.Booking.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Booking.UnitTests.Domain;

public class OrderTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static ReservedSeat Seat(decimal price = 100m) =>
        new(Guid.NewGuid(), "A-1-1", Guid.NewGuid(), "Regular", price);

    private static Order Reserve(params ReservedSeat[] seats) =>
        Order.Reserve(Guid.NewGuid(), Guid.NewGuid(), seats, seatsAlreadyHeld: 0, Now);

    [Fact]
    public void A_reservation_is_a_pending_order_that_ends_after_10_minutes()
    {
        var order = Reserve(Seat(1200m), Seat(500m));

        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Equal(Now.AddMinutes(10), order.ExpiresAtUtc);
        Assert.Equal(2, order.Lines.Count);
    }

    [Fact]
    public void Prices_are_fixed_at_reservation_and_the_total_is_their_sum()
    {
        var order = Reserve(Seat(1200m), Seat(500.50m));

        Assert.Equal([1200m, 500.50m], order.Lines.Select(l => l.Price));
        Assert.Equal(1700.50m, order.Total);
    }

    [Fact]
    public void A_reservation_needs_at_least_one_seat()
    {
        Assert.Throws<DomainException>(() => Reserve());
    }

    [Fact]
    public void The_same_seat_cannot_be_chosen_twice()
    {
        var seat = Seat();

        Assert.Throws<DomainException>(() => Reserve(seat, seat));
    }

    [Theory]
    [InlineData(0, 6, true)]
    [InlineData(0, 7, false)]
    [InlineData(4, 2, true)]
    [InlineData(4, 3, false)]
    [InlineData(6, 1, false)]
    public void A_customer_holds_at_most_6_seats_per_event(int alreadyHeld, int requested, bool allowed)
    {
        var seats = Enumerable.Range(0, requested).Select(_ => Seat()).ToList();

        var reserve = () => Order.Reserve(Guid.NewGuid(), Guid.NewGuid(), seats, alreadyHeld, Now);

        if (allowed)
        {
            Assert.Equal(requested, reserve().Lines.Count);
        }
        else
        {
            Assert.Throws<DomainException>(reserve);
        }
    }

    [Fact]
    public void Time_left_counts_down_and_stops_at_zero()
    {
        var order = Reserve(Seat());

        Assert.Equal(TimeSpan.FromMinutes(10), order.TimeLeft(Now));
        Assert.Equal(TimeSpan.FromMinutes(3), order.TimeLeft(Now.AddMinutes(7)));
        Assert.Equal(TimeSpan.Zero, order.TimeLeft(Now.AddMinutes(10)));
        Assert.False(order.IsReservationActive(Now.AddMinutes(10)));
    }

    [Fact]
    public void Releasing_ends_the_reservation_at_once()
    {
        var order = Reserve(Seat());

        order.Release();

        Assert.Equal(OrderStatus.Expired, order.Status);
        Assert.Equal(TimeSpan.Zero, order.TimeLeft(Now));
        Assert.Throws<DomainException>(() => order.Release());
    }

    [Fact]
    public void A_reservation_expires_only_after_its_time_is_up()
    {
        var order = Reserve(Seat());

        Assert.Throws<DomainException>(() => order.Expire(Now.AddMinutes(9)));

        order.Expire(Now.AddMinutes(10));

        Assert.Equal(OrderStatus.Expired, order.Status);
    }

    [Theory]
    [InlineData("PendingPayment", "Confirmed", true)]
    [InlineData("PendingPayment", "Expired", true)]
    [InlineData("Confirmed", "Cancelled", true)]
    [InlineData("Confirmed", "Refunded", true)]
    [InlineData("Expired", "Confirmed", false)]
    [InlineData("PendingPayment", "Refunded", false)]
    [InlineData("Cancelled", "Confirmed", false)]
    public void Orders_move_only_through_the_states_in_the_SRS(string from, string to, bool allowed)
    {
        Assert.Equal(allowed, Order.CanMove(Enum.Parse<OrderStatus>(from), Enum.Parse<OrderStatus>(to)));
    }

    [Fact]
    public void Every_change_gives_the_order_a_new_version()
    {
        var released = Reserve(Seat());
        var before = released.Version;
        released.Release();
        Assert.NotEqual(before, released.Version);

        var expired = Reserve(Seat());
        before = expired.Version;
        expired.Expire(Now.AddMinutes(10));
        Assert.NotEqual(before, expired.Version);
    }
}