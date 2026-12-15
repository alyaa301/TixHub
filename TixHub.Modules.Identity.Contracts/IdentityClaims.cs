using System.Security.Claims;

namespace TixHub.Modules.Identity.Contracts;

public static class IdentityClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Role = "role";

    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(UserId)?.Value
            ?? throw new InvalidOperationException("The user id claim is missing.");

        return Guid.Parse(value);
    }
}