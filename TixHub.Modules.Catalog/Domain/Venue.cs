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
    private readonly List<Seat> _seats = [];
    public IReadOnlyList<Seat> Seats => _seats;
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
    public void DefineLayout(IReadOnlyList<SectionLayout> sections, bool hasPublishedEvents = false)
    {
        if (hasPublishedEvents)
        {
            throw new DomainException("The layout cannot change while an event at this venue is published or on sale.");
        }

        if (sections.Count == 0)
        {
            throw new DomainException("The layout must have at least one section.");
        }

        var locations = new HashSet<SeatLocation>();

        foreach (var section in sections)
        {
            if (string.IsNullOrWhiteSpace(section.Name) || section.Rows.Count == 0)
            {
                throw new DomainException("Every section needs a name and at least one row.");
            }

            foreach (var row in section.Rows)
            {
                if (string.IsNullOrWhiteSpace(row.Name) || row.Seats <= 0)
                {
                    throw new DomainException($"Row '{row.Name}' in section '{section.Name}' needs a name and at least one seat.");
                }

                for (var number = 1; number <= row.Seats; number++)
                {
                    var location = new SeatLocation(section.Name.Trim(), row.Name.Trim(), number);

                    if (!locations.Add(location))
                    {
                        throw new DomainException($"Seat {location} is defined more than once.");
                    }
                }
            }
        }

        if (locations.Count > Capacity)
        {
            throw new DomainException($"The layout has {locations.Count} seats but the venue capacity is {Capacity}.");
        }

        _seats.Clear();
        _seats.AddRange(locations.Select(location => new Seat(location)));
    }
}