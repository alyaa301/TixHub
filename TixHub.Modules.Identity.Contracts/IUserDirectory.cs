namespace TixHub.Modules.Identity.Contracts;

public interface IUserDirectory
{
    Task<UserSummary?> FindByEmailAsync(string email, CancellationToken cancellationToken);
}

public sealed record UserSummary(Guid UserId, string Email, IReadOnlyList<string> Roles);