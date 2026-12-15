using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TixHub.Modules.Identity.Contracts;
using TixHub.Modules.Identity.Infrastructure;

namespace TixHub.Modules.Identity.Features.GetCurrentUser;

internal static class GetCurrentUser
{
    public sealed record Response(Guid UserId, string Email, IReadOnlyList<string> Roles);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/me", Handle);
    }

    private static async Task<IResult> Handle(
        ClaimsPrincipal principal,
        IdentityDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new Response(u.Id, u.Email, u.Roles))
            .SingleOrDefaultAsync(cancellationToken);

        return user is null ? Results.NotFound() : Results.Ok(user);
    }
}