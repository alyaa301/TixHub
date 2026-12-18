using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.UpdateEventDetails;

internal static class UpdateEventDetails
{
    public sealed record Request(
        string Title,
        string? Description,
        string Category,
        string City,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt);

    public sealed record Response(
        Guid EventId,
        string Title,
        string Description,
        string Category,
        string City,
        DateTime StartsAtUtc,
        DateTime EndsAtUtc,
        string Status);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/events/{eventId:guid}", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Guid eventId,
        Request request,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        TimeProvider timeProvider,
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

        @event.UpdateDetails(
            request.Title,
            request.Description,
            request.Category,
            request.City,
            request.StartsAt.UtcDateTime,
            request.EndsAt.UtcDateTime,
            timeProvider.GetUtcNow().UtcDateTime);

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(
            @event.Id,
            @event.Title,
            @event.Description,
            @event.Category,
            @event.City,
            @event.StartsAtUtc,
            @event.EndsAtUtc,
            @event.Status.ToString()));
    }
}