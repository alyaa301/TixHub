using System.Security.Cryptography;

namespace TixHub.Modules.Booking.Domain;

internal sealed class Ticket
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid SeatId { get; private set; }
    public string SeatLabel { get; private set; } = null!;
    public string TicketCategoryName { get; private set; } = null!;
    public string Code { get; private set; } = null!;
    public DateTime IssuedAtUtc { get; private set; }

    private Ticket() { }

    internal Ticket(Guid eventId, OrderLine line, DateTime nowUtc)
    {
        Id = Guid.CreateVersion7();
        EventId = eventId;
        SeatId = line.SeatId;
        SeatLabel = line.SeatLabel;
        TicketCategoryName = line.TicketCategoryName;
        Code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        IssuedAtUtc = nowUtc;
    }
}