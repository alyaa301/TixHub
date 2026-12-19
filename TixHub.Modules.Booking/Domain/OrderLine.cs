namespace TixHub.Modules.Booking.Domain;

internal sealed class OrderLine
{
    public Guid Id { get; private set; }
    public Guid SeatId { get; private set; }
    public string SeatLabel { get; private set; } = null!;
    public Guid TicketCategoryId { get; private set; }
    public string TicketCategoryName { get; private set; } = null!;
    public decimal Price { get; private set; }

    private OrderLine() { }

    internal OrderLine(ReservedSeat seat)
    {
        Id = Guid.CreateVersion7();
        SeatId = seat.SeatId;
        SeatLabel = seat.SeatLabel;
        TicketCategoryId = seat.TicketCategoryId;
        TicketCategoryName = seat.TicketCategoryName;
        Price = seat.Price;
    }
}