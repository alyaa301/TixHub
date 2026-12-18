using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;

namespace TixHub.Modules.Catalog.Features.GetEventDetails;

internal static class GetEventDetails
{
    public sealed record TicketCategoryItem(
        Guid TicketCategoryId,
        string Name,
        decimal CurrentPrice,
        decimal RegularPrice,
        DateTime? EarlyBirdEndsAtUtc,
        int Seats);

    public sealed record Response(
        Guid EventId,
        string Title,
        string Description,
        string Category,
        string City,
        Guid VenueId,
        string VenueName,
        string VenueAddress,
        DateTime StartsAtUtc,
        DateTime EndsAtUtc,
        string Status,
        DateTime? SalesOpenAtUtc,
        IReadOnlyList<TicketCategoryItem> TicketCategories);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/events/{eventId:guid}", Handle)
            .AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        Guid eventId,
        CatalogDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var ev = await db.Events
            .AsNoTracking()
            .Include(e => e.TicketCategories)
            .Where(e => e.Id == eventId)
            .Where(e => e.Status == EventStatus.Published
                     || e.Status == EventStatus.OnSale
                     || e.Status == EventStatus.SoldOut
                     || e.Status == EventStatus.Completed)
            .SingleOrDefaultAsync(cancellationToken);

        if (ev is null)
        {
            return Results.NotFound();
        }

        var venue = await db.Venues
            .AsNoTracking()
            .Where(v => v.Id == ev.VenueId)
            .Select(v => new { v.Name, v.Address })
            .SingleAsync(cancellationToken);

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var categories = ev.TicketCategories
            .OrderByDescending(c => c.Price)
            .ThenBy(c => c.Name)
            .Select(c =>
            {
                var currentPrice = c.PriceAt(nowUtc);
                var earlyBirdEndsAt = currentPrice < c.Price ? c.EarlyBirdEndsAtUtc : null;

                return new TicketCategoryItem(
                    c.Id, c.Name, currentPrice, c.Price, earlyBirdEndsAt, c.SeatIds.Count);
            })
            .ToList();

        return Results.Ok(new Response(
            ev.Id,
            ev.Title,
            ev.Description,
            ev.Category,
            ev.City,
            ev.VenueId,
            venue.Name,
            venue.Address,
            ev.StartsAtUtc,
            ev.EndsAtUtc,
            ev.Status.ToString(),
            ev.SalesOpenAtUtc,
            categories));
    }
}