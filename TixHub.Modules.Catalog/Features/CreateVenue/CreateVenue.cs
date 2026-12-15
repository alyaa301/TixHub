using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TixHub.Modules.Catalog.Domain;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.CreateVenue;

internal static class CreateVenue
{
    public sealed record Request(string Name, string Address, int Capacity);

    public sealed record Response(Guid VenueId, string Name, string Address, int Capacity);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/venues", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Request request,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var venue = Venue.Create(principal.GetUserId(), request.Name, request.Address, request.Capacity);

        db.Venues.Add(venue);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created(
            $"/api/catalog/venues/{venue.Id}",
            new Response(venue.Id, venue.Name, venue.Address, venue.Capacity));
    }
}