using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Contracts;
using TixHub.Modules.Booking.Domain;

namespace TixHub.Modules.Booking.Infrastructure;

internal sealed class SeatAvailability(BookingDbContext db, TimeProvider timeProvider) : ISeatAvailability
{
    public async Task<IReadOnlySet<Guid>> GetTakenSeatIdsAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var seatIds = await db.TakenSeats
            .Where(t => t.EventId == eventId)
            .Join(db.Orders, t => t.OrderId, o => o.Id, (t, o) => new { t.SeatId, o.Status, o.ExpiresAtUtc })
            .Where(x => x.Status != OrderStatus.PendingPayment || x.ExpiresAtUtc > nowUtc)
            .Select(x => x.SeatId)
            .ToListAsync(cancellationToken);

        return seatIds.ToHashSet();
    }
}