namespace TixHub.Modules.Identity.Contracts;

public static class Role
{
    public const string Customer = "Customer";
    public const string Organizer = "Organizer";
    public const string GateStaff = "GateStaff";
    public const string Administrator = "Administrator";

    public static readonly IReadOnlyList<string> All =
        [Customer, Organizer, GateStaff, Administrator];

    public static readonly IReadOnlyList<string> GrantableByAdmin =
        [Organizer, GateStaff];

    public static bool IsValid(string role) => All.Contains(role);
}