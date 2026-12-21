using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Contracts;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;

namespace TixHub.Modules.Catalog.Features.GetSeatMap;

internal static class GetSeatMap
{
    public sealed record CategoryItem(Guid TicketCategoryId, string Name, decimal CurrentPrice);

    public sealed record SeatItem(Guid SeatId, int Number, Guid TicketCategoryId, bool Available);

    public sealed record RowItem(string Name, IReadOnlyList<SeatItem> Seats);

    public sealed record SectionItem(string Name, IReadOnlyList<RowItem> Rows);

    public sealed record Response(
        Guid EventId,
        string Status,
        int TotalSeats,
        int AvailableSeats,
        IReadOnlyList<CategoryItem> Categories,
        IReadOnlyList<SectionItem> Sections);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/events/{eventId:guid}/seats", Handle)
            .AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        Guid eventId,
        CatalogDbContext db,
        ISeatAvailability seatAvailability,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var ev = await db.Events
            .AsNoTracking()
            .Include(e => e.TicketCategories)
            .Where(e => e.Id == eventId)
            .Where(e => e.Status == EventStatus.Published
                     || e.Status == EventStatus.OnSale
                     || e.Status == EventStatus.SoldOut)
            .SingleOrDefaultAsync(cancellationToken);

        if (ev is null)
        {
            return Results.NotFound();
        }

        var seats = await db.Venues
            .AsNoTracking()
            .Where(v => v.Id == ev.VenueId)
            .SelectMany(v => v.Seats)
            .OrderBy(s => s.Section)
            .ThenBy(s => s.Row)
            .ThenBy(s => s.Number)
            .ToListAsync(cancellationToken);

        var categoryOfSeat = ev.TicketCategories
            .SelectMany(c => c.SeatIds, (c, seatId) => new { seatId, c.Id })
            .ToDictionary(x => x.seatId, x => x.Id);

        var unavailableSeatIds = await seatAvailability.GetTakenSeatIdsAsync(ev.Id, cancellationToken);
        var sections = seats
            .GroupBy(s => s.Section)
            .Select(section => new SectionItem(
                section.Key,
                section
                    .GroupBy(s => s.Row)
                    .Select(row => new RowItem(
                        row.Key,
                        row.Select(s => new SeatItem(
                                s.Id,
                                s.Number,
                                categoryOfSeat[s.Id],
                                !unavailableSeatIds.Contains(s.Id)))
                            .ToList()))
                    .ToList()))
            .ToList();

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var categories = ev.TicketCategories
            .OrderByDescending(c => c.Price)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryItem(c.Id, c.Name, c.PriceAt(nowUtc)))
            .ToList();

        return Results.Ok(new Response(
            ev.Id,
            ev.Status.ToString(),
            seats.Count,
            seats.Count - unavailableSeatIds.Count,
            categories,
            sections));
    }
}