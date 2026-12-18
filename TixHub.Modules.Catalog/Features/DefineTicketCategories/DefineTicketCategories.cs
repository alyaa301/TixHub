using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.DefineTicketCategories;

internal static class DefineTicketCategories
{
    public sealed record Request(IReadOnlyList<CategoryRequest> Categories);

    public sealed record CategoryRequest(
        string Name,
        decimal Price,
        IReadOnlyList<CoverRequest> Covers,
        decimal? EarlyBirdPrice,
        DateTimeOffset? EarlyBirdEndsAt);
    public sealed record CoverRequest(string Section, string? Row);

    public sealed record Response(Guid EventId, IReadOnlyList<CategoryResponse> Categories, int TotalSeats, int UncoveredSeats);

    public sealed record CategoryResponse(
        Guid TicketCategoryId,
        string Name,
        decimal Price,
        decimal? EarlyBirdPrice,
        DateTime? EarlyBirdEndsAtUtc,
        int Seats);
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/events/{eventId:guid}/ticket-categories", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Guid eventId,
        Request request,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var @event = await db.Events
            .Include(e => e.TicketCategories)
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

        if (@event is null)
        {
            return Results.NotFound();
        }

        if (@event.OrganizerId != principal.GetUserId())
        {
            return Results.Forbid();
        }

        var venue = await db.Venues
            .Include(v => v.Seats)
            .FirstAsync(v => v.Id == @event.VenueId, cancellationToken);

        var categories = request.Categories
     .Select(c => new TicketCategoryInput(
         c.Name,
         c.Price,
         c.Covers.Select(cover => new SeatSelector(cover.Section, cover.Row)).ToList(),
         c.EarlyBirdPrice,
         c.EarlyBirdEndsAt?.UtcDateTime))
     .ToList();

        @event.DefineTicketCategories(venue, categories);

        await db.SaveChangesAsync(cancellationToken);

        var coveredSeats = @event.TicketCategories.Sum(c => c.SeatIds.Count);

        return Results.Ok(new Response(
            @event.Id,
            @event.TicketCategories
                .Select(c => new CategoryResponse(c.Id, c.Name, c.Price, c.EarlyBirdPrice, c.EarlyBirdEndsAtUtc, c.SeatIds.Count)).ToList(),
            venue.Seats.Count,
            venue.Seats.Count - coveredSeats));
    }
}