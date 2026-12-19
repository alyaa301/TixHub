namespace TixHub.Modules.Booking.Domain;

internal sealed record ReservedSeat(Guid SeatId, string SeatLabel, Guid TicketCategoryId, string TicketCategoryName, decimal Price);