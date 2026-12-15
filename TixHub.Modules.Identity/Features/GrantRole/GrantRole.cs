using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Identity.Domain;
using TixHub.Modules.Identity.Infrastructure;
using TixHub.Modules.Identity.Contracts;
namespace TixHub.Modules.Identity.Features.GrantRole;

internal static class GrantRole
{
    public sealed record Request(string Role);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/users/{userId:guid}/roles", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Administrator));
    }

    private static async Task<IResult> Handle(
        Guid userId,
        Request request,
        IdentityDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Role.GrantableByAdmin.Contains(request.Role))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["role"] = [$"Role must be one of: {string.Join(", ", Role.GrantableByAdmin)}."]
            });
        }

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        user.GrantRole(request.Role);
        await db.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}