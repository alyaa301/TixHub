using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Identity.Infrastructure;

internal sealed class UserDirectory(IdentityDbContext db) : IUserDirectory
{
    public async Task<UserSummary?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        return user is null ? null : new UserSummary(user.Id, user.Email, user.Roles);
    }
}