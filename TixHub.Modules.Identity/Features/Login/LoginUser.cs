using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Identity.Domain;
using TixHub.Modules.Identity.Infrastructure;

namespace TixHub.Modules.Identity.Features.Login;

internal static class LoginUser
{
    public sealed record Request(string Email, string Password);

    public sealed record Response(string AccessToken, DateTime ExpiresAtUtc);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/login", Handle).AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        Request request,
        IdentityDbContext db,
        IPasswordHasher<User> passwordHasher,
        TokenProvider tokenProvider,
        CancellationToken cancellationToken)
    {
        var email = (request.Email ?? "").Trim().ToLowerInvariant();

        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null)
        {
            return Results.Unauthorized();
        }

        var result = passwordHasher.VerifyHashedPassword(null!, user.PasswordHash, request.Password ?? "");
        if (result == PasswordVerificationResult.Failed)
        {
            return Results.Unauthorized();
        }

        var (token, expiresAtUtc) = tokenProvider.Create(user);

        return Results.Ok(new Response(token, expiresAtUtc));
    }
}