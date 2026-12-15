using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.GetVenue;

internal static class GetVenue
{
    public sealed record RowResponse(string Name, int Seats);

    public sealed record SectionResponse(string Name, IReadOnlyList<RowResponse> Rows);

    public sealed record Response(
        Guid VenueId,
        string Name,
        string Address,
        int Capacity,
        int TotalSeats,
        IReadOnlyList<SectionResponse> Sections);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/venues/{venueId:guid}", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Guid venueId,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var venue = await db.Venues
            .AsNoTracking()
            .Where(v => v.Id == venueId)
            .Select(v => new { v.Id, v.OrganizerId, v.Name, v.Address, v.Capacity })
            .SingleOrDefaultAsync(cancellationToken);

        if (venue is null)
        {
            return Results.NotFound();
        }

        if (venue.OrganizerId != principal.GetUserId())
        {
            return Results.Forbid();
        }

        var rows = await db.Venues
            .AsNoTracking()
            .Where(v => v.Id == venueId)
            .SelectMany(v => v.Seats)
            .GroupBy(s => new { s.Section, s.Row })
            .Select(g => new { g.Key.Section, g.Key.Row, Seats = g.Count() })
            .ToListAsync(cancellationToken);

        var sections = rows
            .GroupBy(r => r.Section)
            .OrderBy(g => g.Key)
            .Select(g => new SectionResponse(
                g.Key,
                g.OrderBy(r => r.Row).Select(r => new RowResponse(r.Row, r.Seats)).ToList()))
            .ToList();

        return Results.Ok(new Response(
            venue.Id, venue.Name, venue.Address, venue.Capacity, rows.Sum(r => r.Seats), sections));
    }
}