using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.Domain;

internal sealed class Event
{
    public Guid Id { get; private set; }
    public Guid VenueId { get; private set; }
    public Guid OrganizerId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string City { get; private set; } = null!;
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }
    public EventStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Event() { }

    public static Event Create(
        Venue venue,
        string title,
        string? description,
        string category,
        string city,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Event title is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("Event category is required.");
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            throw new DomainException("Event city is required.");
        }

        if (startsAtUtc <= nowUtc)
        {
            throw new DomainException("The event must start in the future.");
        }

        if (endsAtUtc <= startsAtUtc)
        {
            throw new DomainException("The event must end after it starts.");
        }

        return new Event
        {
            Id = Guid.CreateVersion7(),
            VenueId = venue.Id,
            OrganizerId = venue.OrganizerId,
            Title = title.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Category = category.Trim(),
            City = city.Trim(),
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            Status = EventStatus.Draft,
            CreatedAtUtc = nowUtc
        };
    }
}