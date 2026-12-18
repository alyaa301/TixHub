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
    private readonly List<TicketCategory> _ticketCategories = [];
    public IReadOnlyList<TicketCategory> TicketCategories => _ticketCategories;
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
    public void DefineTicketCategories(Venue venue, IReadOnlyList<TicketCategoryInput> categories)
    {
        if (venue.Id != VenueId)
        {
            throw new ArgumentException("The venue does not belong to this event.", nameof(venue));
        }

        if (Status is not (EventStatus.Draft or EventStatus.Published))
        {
            throw new DomainException($"Prices and seat assignment cannot change while the event is {Status}.");
        }

        if (categories.Count == 0)
        {
            throw new DomainException("The event needs at least one ticket category.");
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var categoryOfSeat = new Dictionary<Guid, string>();
        var newCategories = new List<TicketCategory>();

        foreach (var input in categories)
        {
            if (string.IsNullOrWhiteSpace(input.Name))
            {
                throw new DomainException("Every ticket category needs a name.");
            }

            var name = input.Name.Trim();

            if (!names.Add(name))
            {
                throw new DomainException($"Ticket category '{name}' is defined more than once.");
            }

            if (!IsValidPrice(input.Price))
            {
                throw new DomainException($"The price of '{name}' must be greater than zero with at most two decimal places.");
            }

            var hasEarlyBirdPrice = input.EarlyBirdPrice is not null;
            var hasEarlyBirdEnd = input.EarlyBirdEndsAtUtc is not null;

            if (hasEarlyBirdPrice != hasEarlyBirdEnd)
            {
                throw new DomainException($"The early-bird offer of '{name}' needs both a price and an end date.");
            }

            if (hasEarlyBirdPrice)
            {
                if (!IsValidPrice(input.EarlyBirdPrice!.Value) || input.EarlyBirdPrice >= input.Price)
                {
                    throw new DomainException($"The early-bird price of '{name}' must be lower than its price, with at most two decimal places.");
                }

                if (input.EarlyBirdEndsAtUtc >= StartsAtUtc)
                {
                    throw new DomainException($"The early-bird offer of '{name}' must end before the event starts.");
                }
            }

            if (input.Covers.Count == 0)
            {
                throw new DomainException($"Ticket category '{name}' must cover at least one seat.");
            }

            var seatIds = new List<Guid>();

            foreach (var cover in input.Covers)
            {
                var section = cover.Section?.Trim();
                var row = cover.Row?.Trim();

                var matches = venue.Seats
                    .Where(s => s.Section == section && (row == null || s.Row == row))
                    .ToList();

                if (matches.Count == 0)
                {
                    throw new DomainException($"No seats in the venue match section '{section}'{(row == null ? "" : $" row '{row}'")}.");
                }

                foreach (var seat in matches)
                {
                    if (!categoryOfSeat.TryAdd(seat.Id, name))
                    {
                        throw new DomainException($"Seat {seat.Location} is covered more than once ('{categoryOfSeat[seat.Id]}' and '{name}').");
                    }

                    seatIds.Add(seat.Id);
                }
            }

            newCategories.Add(new TicketCategory(name, input.Price, input.EarlyBirdPrice, input.EarlyBirdEndsAtUtc, seatIds));
        }

        _ticketCategories.Clear();
        _ticketCategories.AddRange(newCategories);
    }

    private static bool IsValidPrice(decimal price) =>
        price > 0 && decimal.Round(price, 2) == price;
}