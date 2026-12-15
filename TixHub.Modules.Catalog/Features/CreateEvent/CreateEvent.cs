using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.CreateEvent;

internal static class CreateEvent
{
    public sealed record Request(
        Guid VenueId,
        string Title,
        string? Description,
        string Category,
        string City,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt);

    public sealed record Response(Guid EventId, string Title, string Status, DateTime StartsAtUtc, DateTime EndsAtUtc);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/events", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Request request,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var venue = await db.Venues.FirstOrDefaultAsync(v => v.Id == request.VenueId, cancellationToken);

        if (venue is null)
        {
            return Results.NotFound();
        }

        if (venue.OrganizerId != principal.GetUserId())
        {
            return Results.Forbid();
        }

        var @event = Event.Create(
            venue,
            request.Title,
            request.Description,
            request.Category,
            request.City,
            request.StartsAt.UtcDateTime,
            request.EndsAt.UtcDateTime,
            timeProvider.GetUtcNow().UtcDateTime);

        db.Events.Add(@event);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created(
            $"/api/catalog/events/{@event.Id}",
            new Response(@event.Id, @event.Title, @event.Status.ToString(), @event.StartsAtUtc, @event.EndsAtUtc));
    }
}