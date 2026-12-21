using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Contracts;
using TixHub.Modules.Catalog.Domain;

namespace TixHub.Modules.Catalog.Infrastructure;

internal sealed class SeatCatalog(CatalogDbContext db) : ISeatCatalog
{
    public async Task<SeatsForSale?> GetSeatsForSaleAsync(
        Guid eventId,
        IReadOnlyCollection<Guid> seatIds,
        DateTime reservedAtUtc,
        CancellationToken cancellationToken)
    {
        var ev = await db.Events
            .AsNoTracking()
            .Include(e => e.TicketCategories)
            .Where(e => e.Id == eventId && e.Status != EventStatus.Draft)
            .SingleOrDefaultAsync(cancellationToken);

        if (ev is null)
        {
            return null;
        }

        var seats = await db.Venues
            .AsNoTracking()
            .Where(v => v.Id == ev.VenueId)
            .SelectMany(v => v.Seats)
            .Where(s => seatIds.Contains(s.Id))
            .ToListAsync(cancellationToken);

        var categoryOfSeat = ev.TicketCategories
            .SelectMany(c => c.SeatIds, (category, seatId) => new { seatId, category })
            .ToDictionary(x => x.seatId, x => x.category);

        var seatsForSale = seats
            .Select(s =>
            {
                var category = categoryOfSeat[s.Id];
                return new SeatForSale(s.Id, s.Location.ToString(), category.Id, category.Name, category.PriceAt(reservedAtUtc));
            })
            .ToList();

        return new SeatsForSale(ev.Id, ev.Status == EventStatus.OnSale, ev.Status.ToString(), seatsForSale);
    }
}