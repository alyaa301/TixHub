using System.Net.Mail;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Identity.Domain;
using TixHub.Modules.Identity.Infrastructure;

namespace TixHub.Modules.Identity.Features.Register;

internal static class RegisterUser
{
    public sealed record Request(string Email, string Password);

    public sealed record Response(Guid UserId, string Email);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/register", Handle).AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        Request request,
        IdentityDbContext db,
        IPasswordHasher<User> passwordHasher,
        CancellationToken cancellationToken)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return Results.Conflict(new { error = "Email is already registered." });
        }

        var passwordHash = passwordHasher.HashPassword(null!, request.Password);
        var user = User.Register(email, passwordHash);

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Results.Conflict(new { error = "Email is already registered." });
        }

        return Results.Ok(new Response(user.Id, user.Email));
    }

    private static Dictionary<string, string[]> Validate(Request request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Email) || !MailAddress.TryCreate(request.Email, out _))
        {
            errors["email"] = ["A valid email is required."];
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 8)
        {
            errors["password"] = ["Password must be at least 8 characters."];
        }

        return errors;
    }
}