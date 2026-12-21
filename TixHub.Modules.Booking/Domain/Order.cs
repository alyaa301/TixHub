using TixHub.SharedKernel;

namespace TixHub.Modules.Booking.Domain;

internal sealed class Order
{
    public static readonly TimeSpan ReservationDuration = TimeSpan.FromMinutes(10);
    public const int MaxSeatsPerEvent = 6;

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid EventId { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Total { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public Guid Version { get; private set; }
    private readonly List<OrderLine> _lines = [];
    public IReadOnlyList<OrderLine> Lines => _lines;
    private readonly List<PaymentAttempt> _payments = [];
    public IReadOnlyList<PaymentAttempt> Payments => _payments;
    private readonly List<Ticket> _tickets = [];
    public IReadOnlyList<Ticket> Tickets => _tickets;

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.PendingPayment] = [OrderStatus.Confirmed, OrderStatus.Expired],
        [OrderStatus.Confirmed] = [OrderStatus.Cancelled, OrderStatus.Refunded],
        [OrderStatus.Cancelled] = [],
        [OrderStatus.Refunded] = [],
        [OrderStatus.Expired] = []
    };

    private Order() { }

    public static Order Reserve(
        Guid customerId,
        Guid eventId,
        IReadOnlyList<ReservedSeat> seats,
        int seatsAlreadyHeld,
        DateTime nowUtc)
    {
        if (seats.Count == 0)
        {
            throw new DomainException("Choose at least one seat.");
        }

        if (seats.Select(s => s.SeatId).Distinct().Count() != seats.Count)
        {
            throw new DomainException("The same seat is chosen more than once.");
        }

        if (seatsAlreadyHeld + seats.Count > MaxSeatsPerEvent)
        {
            var canAdd = Math.Max(0, MaxSeatsPerEvent - seatsAlreadyHeld);
            throw new DomainException(
                $"A customer may hold at most {MaxSeatsPerEvent} seats per event. You already hold {seatsAlreadyHeld}, so you can add {canAdd} more.");
        }

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            EventId = eventId,
            Status = OrderStatus.PendingPayment,
            CreatedAtUtc = nowUtc,
            ExpiresAtUtc = nowUtc + ReservationDuration,
            Version = Guid.NewGuid()
        };

        order._lines.AddRange(seats.Select(seat => new OrderLine(seat)));
        order.Total = order._lines.Sum(line => line.Price);

        return order;
    }

    public bool IsReservationActive(DateTime nowUtc) =>
        Status == OrderStatus.PendingPayment && nowUtc < ExpiresAtUtc;

    public TimeSpan TimeLeft(DateTime nowUtc) =>
        IsReservationActive(nowUtc) ? ExpiresAtUtc - nowUtc : TimeSpan.Zero;

    public bool HasPaymentInProgress => _payments.Any(p => p.Status == PaymentStatus.Pending);

    public PaymentAttempt StartPayment(DateTime nowUtc)
    {
        if (Status == OrderStatus.Confirmed)
        {
            throw new DomainException("This order is already paid.");
        }

        if (!IsReservationActive(nowUtc))
        {
            throw new DomainException("The reservation has ended. Reserve the seats again to buy them.");
        }

        if (HasPaymentInProgress)
        {
            throw new DomainException("A payment for this order is already in progress. Wait for its result.");
        }

        var payment = new PaymentAttempt(Total, nowUtc);
        _payments.Add(payment);
        MarkChanged();

        return payment;
    }

    public void PaymentSucceeded(Guid paymentId, Guid chargeId, DateTime nowUtc)
    {
        var payment = Payment(paymentId);

        if (Status == OrderStatus.PendingPayment)
        {
            payment.Succeed(chargeId, nowUtc);
            MoveTo(OrderStatus.Confirmed);
            _tickets.AddRange(_lines.Select(line => new Ticket(EventId, line, nowUtc)));
            return;
        }

        payment.SucceedTooLate(chargeId,
            "The payment arrived after the reservation ended and the seats were released, so it is refunded in full.",
            nowUtc);
        MarkChanged();
    }

    public void PaymentDeclined(Guid paymentId, string reason, DateTime nowUtc)
    {
        Payment(paymentId).Fail(PaymentStatus.Declined, reason, nowUtc);
        MarkChanged();
    }

    public void PaymentFailed(Guid paymentId, string reason, DateTime nowUtc)
    {
        Payment(paymentId).Fail(PaymentStatus.Failed, reason, nowUtc);
        MarkChanged();
    }

    public void PaymentRefunded(Guid paymentId, Guid refundId)
    {
        Payment(paymentId).Refunded(refundId);
        MarkChanged();
    }

    public void Release()
    {
        if (Status != OrderStatus.PendingPayment)
        {
            throw new DomainException($"Only a reservation waiting for payment can be released (the order is {Status}).");
        }

        if (HasPaymentInProgress)
        {
            throw new DomainException("A payment for this order is in progress. Wait for its result before releasing the seats.");
        }

        MoveTo(OrderStatus.Expired);
    }

    public void Expire(DateTime nowUtc)
    {
        if (nowUtc < ExpiresAtUtc)
        {
            throw new DomainException($"The reservation is valid until {ExpiresAtUtc:u}.");
        }

        MoveTo(OrderStatus.Expired);
    }

    private PaymentAttempt Payment(Guid paymentId) =>
        _payments.SingleOrDefault(p => p.Id == paymentId)
        ?? throw new DomainException("There is no such payment for this order.");

    internal static bool CanMove(OrderStatus from, OrderStatus to) =>
        AllowedTransitions[from].Contains(to);

    private void MoveTo(OrderStatus next)
    {
        if (!CanMove(Status, next))
        {
            throw new DomainException($"An order cannot move from {Status} to {next}.");
        }

        Status = next;
        MarkChanged();
    }

    private void MarkChanged() => Version = Guid.NewGuid();
}