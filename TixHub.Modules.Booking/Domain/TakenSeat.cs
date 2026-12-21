namespace TixHub.Modules.Booking.Domain;

internal sealed class TakenSeat
{
    public Guid EventId { get; private set; }
    public Guid SeatId { get; private set; }
    public Guid OrderId { get; private set; }

    private TakenSeat() { }

    internal TakenSeat(Guid eventId, Guid seatId, Guid orderId)
    {
        EventId = eventId;
        SeatId = seatId;
        OrderId = orderId;
    }
}