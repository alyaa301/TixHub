using TixHub.Modules.Booking.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Booking.UnitTests.Domain;

public class OrderPaymentTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Order ReserveTwoSeats() =>
        Order.Reserve(Guid.NewGuid(), Guid.NewGuid(),
            [
                new ReservedSeat(Guid.NewGuid(), "A-1-1", Guid.NewGuid(), "VIP", 1500m),
                new ReservedSeat(Guid.NewGuid(), "A-1-2", Guid.NewGuid(), "VIP", 1500m)
            ],
            seatsAlreadyHeld: 0, Now);

    [Fact]
    public void A_payment_charges_exactly_the_order_total()
    {
        var order = ReserveTwoSeats();

        var payment = order.StartPayment(Now.AddMinutes(1));

        Assert.Equal(3000m, payment.Amount);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.True(order.HasPaymentInProgress);
    }

    [Fact]
    public void Each_payment_has_its_own_idempotency_key()
    {
        var order = ReserveTwoSeats();
        var first = order.StartPayment(Now);
        order.PaymentDeclined(first.Id, "The card was declined.", Now);

        var second = order.StartPayment(Now);

        Assert.NotEqual(first.IdempotencyKey, second.IdempotencyKey);
    }

    [Fact]
    public void Starting_a_payment_changes_the_version()
    {
        var order = ReserveTwoSeats();
        var before = order.Version;

        order.StartPayment(Now);

        Assert.NotEqual(before, order.Version);
    }

    [Fact]
    public void A_successful_payment_confirms_the_order_and_issues_one_ticket_per_seat()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now);
        var chargeId = Guid.NewGuid();

        order.PaymentSucceeded(payment.Id, chargeId, Now.AddSeconds(3));

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal(chargeId, payment.ChargeId);
        Assert.Equal(order.Lines.Select(l => l.SeatId), order.Tickets.Select(t => t.SeatId));
        Assert.All(order.Tickets, t => Assert.Equal(order.EventId, t.EventId));
    }

    [Fact]
    public void Ticket_codes_are_long_random_and_unique()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now);

        order.PaymentSucceeded(payment.Id, Guid.NewGuid(), Now);

        Assert.All(order.Tickets, t => Assert.Matches("^[0-9A-F]{32}$", t.Code));
        Assert.Equal(2, order.Tickets.Select(t => t.Code).Distinct().Count());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_declined_or_failed_payment_leaves_the_order_unpaid_and_can_be_retried(bool declined)
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now);

        if (declined)
        {
            order.PaymentDeclined(payment.Id, "The card was declined.", Now);
        }
        else
        {
            order.PaymentFailed(payment.Id, "The payment gateway had a temporary problem.", Now);
        }

        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Empty(order.Tickets);
        Assert.False(order.HasPaymentInProgress);
        Assert.NotNull(payment.Reason);

        var retry = order.StartPayment(Now.AddMinutes(1));
        Assert.Equal(2, order.Payments.Count);
        Assert.Equal(PaymentStatus.Pending, retry.Status);
    }

    [Fact]
    public void Only_one_payment_can_be_in_progress()
    {
        var order = ReserveTwoSeats();
        order.StartPayment(Now);

        Assert.Throws<DomainException>(() => order.StartPayment(Now));
    }

    [Fact]
    public void A_payment_cannot_start_after_the_reservation_ends()
    {
        var order = ReserveTwoSeats();

        Assert.Throws<DomainException>(() => order.StartPayment(order.ExpiresAtUtc));
    }

    [Fact]
    public void A_paid_order_cannot_be_paid_again()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now);
        order.PaymentSucceeded(payment.Id, Guid.NewGuid(), Now);

        var exception = Assert.Throws<DomainException>(() => order.StartPayment(Now));
        Assert.Contains("already paid", exception.Message);
    }

    [Fact]
    public void A_result_is_applied_only_once()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now);
        order.PaymentSucceeded(payment.Id, Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => order.PaymentSucceeded(payment.Id, Guid.NewGuid(), Now));
        Assert.Throws<DomainException>(() => order.PaymentDeclined(payment.Id, "late decline", Now));
        Assert.Equal(2, order.Tickets.Count);
    }

    [Fact]
    public void A_payment_that_succeeds_after_the_reservation_ended_is_refunded_and_no_ticket_is_issued()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now.AddMinutes(9));
        order.Expire(order.ExpiresAtUtc);

        order.PaymentSucceeded(payment.Id, Guid.NewGuid(), order.ExpiresAtUtc.AddSeconds(20));

        Assert.Equal(OrderStatus.Expired, order.Status);
        Assert.Equal(PaymentStatus.RefundPending, payment.Status);
        Assert.Contains("refunded in full", payment.Reason);
        Assert.Empty(order.Tickets);
    }

    [Fact]
    public void A_recorded_refund_completes_the_late_payment()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now.AddMinutes(9));
        order.Expire(order.ExpiresAtUtc);
        order.PaymentSucceeded(payment.Id, Guid.NewGuid(), order.ExpiresAtUtc);
        var refundId = Guid.NewGuid();

        order.PaymentRefunded(payment.Id, refundId);

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal(refundId, payment.RefundId);
    }

    [Fact]
    public void A_successful_payment_cannot_be_refunded_as_late()
    {
        var order = ReserveTwoSeats();
        var payment = order.StartPayment(Now);
        order.PaymentSucceeded(payment.Id, Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => order.PaymentRefunded(payment.Id, Guid.NewGuid()));
    }

    [Fact]
    public void Seats_cannot_be_released_while_a_payment_is_in_progress()
    {
        var order = ReserveTwoSeats();
        order.StartPayment(Now);

        Assert.Throws<DomainException>(() => order.Release());
    }

    [Fact]
    public void An_unknown_payment_is_rejected()
    {
        var order = ReserveTwoSeats();

        Assert.Throws<DomainException>(() => order.PaymentSucceeded(Guid.NewGuid(), Guid.NewGuid(), Now));
    }
}