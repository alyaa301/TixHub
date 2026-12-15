using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.Domain;

internal sealed class Venue
{
    public Guid Id { get; private set; }
    public Guid OrganizerId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Address { get; private set; } = null!;
    public int Capacity { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Venue() { }

    public static Venue Create(Guid organizerId, string name, string address, int capacity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Venue name is required.");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("Venue address is required.");
        }

        if (capacity <= 0)
        {
            throw new DomainException("Venue capacity must be greater than zero.");
        }

        return new Venue
        {
            Id = Guid.CreateVersion7(),
            OrganizerId = organizerId,
            Name = name.Trim(),
            Address = address.Trim(),
            Capacity = capacity,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}