namespace TixHub.Modules.Catalog.Domain;

internal sealed class GateStaffAssignment
{
    public Guid StaffUserId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }

    private GateStaffAssignment() { }

    internal GateStaffAssignment(Guid staffUserId, DateTime assignedAtUtc)
    {
        StaffUserId = staffUserId;
        AssignedAtUtc = assignedAtUtc;
    }
}