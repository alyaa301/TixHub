using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Domain;

namespace TixHub.Modules.Booking.Infrastructure;

internal static class ReservationExpiry
{
    // BR-2: an ended reservation becomes Expired and its seats go back on sale. The caller saves.
    public static async Task<int> ExpireAsync(
        BookingDbContext db,
        IReadOnlyList<Order> endedReservations,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var orderIds = endedReservations.Select(o => o.Id).ToList();
        var takenSeats = await db.TakenSeats
            .Where(t => orderIds.Contains(t.OrderId))
            .ToListAsync(cancellationToken);

        foreach (var order in endedReservations)
        {
            order.Expire(nowUtc);
        }

        db.TakenSeats.RemoveRange(takenSeats);

        return takenSeats.Count;
    }
}