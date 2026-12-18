using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.PublishEvent;

internal static class PublishEvent
{
    public sealed record Request(DateTimeOffset SalesOpenAt);

    public sealed record Response(Guid EventId, string Status, DateTime SalesOpenAtUtc);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/events/{eventId:guid}/publish", Handle)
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

        @event.Publish(venue, request.SalesOpenAt.UtcDateTime);

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(@event.Id, @event.Status.ToString(), @event.SalesOpenAtUtc!.Value));
    }
}