using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.DefineVenueLayout;

internal static class DefineVenueLayout
{
    public sealed record RowRequest(string Name, int Seats);

    public sealed record SectionRequest(string Name, List<RowRequest> Rows);

    public sealed record Request(List<SectionRequest> Sections);

    public sealed record Response(Guid VenueId, int TotalSeats, int Capacity);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/venues/{venueId:guid}/layout", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Guid venueId,
        Request request,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var venue = await db.Venues
            .Include(v => v.Seats)
            .SingleOrDefaultAsync(v => v.Id == venueId, cancellationToken);

        if (venue is null)
        {
            return Results.NotFound();
        }

        if (venue.OrganizerId != principal.GetUserId())
        {
            return Results.Forbid();
        }

        var sections = (request.Sections ?? [])
            .Select(s => new SectionLayout(
                s.Name,
                (s.Rows ?? []).Select(r => new RowLayout(r.Name, r.Seats)).ToList()))
            .ToList();

        var hasPublishedEvents = await db.Events.AnyAsync(
            e => e.VenueId == venue.Id &&
                 (e.Status == EventStatus.Published || e.Status == EventStatus.OnSale || e.Status == EventStatus.SoldOut),
            cancellationToken);

        venue.DefineLayout(sections, hasPublishedEvents); await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(venue.Id, venue.Seats.Count, venue.Capacity));
    }
}