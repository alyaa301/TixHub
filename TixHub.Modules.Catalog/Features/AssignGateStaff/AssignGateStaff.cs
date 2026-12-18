using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Catalog.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Catalog.Features.AssignGateStaff;

internal static class AssignGateStaff
{
    public sealed record Request(string Email);

    public sealed record Response(Guid EventId, Guid StaffUserId, string Email, int AssignedGateStaff);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/events/{eventId:guid}/gate-staff", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Organizer));
    }

    private static async Task<IResult> Handle(
        Guid eventId,
        Request request,
        ClaimsPrincipal principal,
        CatalogDbContext db,
        IUserDirectory userDirectory,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var @event = await db.Events
            .Include(e => e.GateStaff)
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

        if (@event is null)
        {
            return Results.NotFound();
        }

        if (@event.OrganizerId != principal.GetUserId())
        {
            return Results.Forbid();
        }

        var staff = string.IsNullOrWhiteSpace(request.Email)
            ? null
            : await userDirectory.FindByEmailAsync(request.Email, cancellationToken);

        if (staff is null || !staff.Roles.Contains(Role.GateStaff))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Not a gate staff member",
                detail: $"'{request.Email}' is not a registered user with the {Role.GateStaff} role.");
        }

        @event.AssignGateStaff(staff.UserId, timeProvider.GetUtcNow().UtcDateTime);

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(@event.Id, staff.UserId, staff.Email, @event.GateStaff.Count));
    }
}