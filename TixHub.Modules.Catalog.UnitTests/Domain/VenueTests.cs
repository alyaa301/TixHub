using TixHub.Modules.Catalog.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class VenueTests
{
    private static Venue CreateVenue(int capacity = 20) =>
        Venue.Create(Guid.NewGuid(), "Cairo Stadium", "Nasr City", capacity);

    private static SectionLayout Section(string name, params (string Row, int Seats)[] rows) =>
        new(name, rows.Select(r => new RowLayout(r.Row, r.Seats)).ToList());

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_rejects_capacity_that_is_not_positive(int capacity)
    {
        var exception = Assert.Throws<DomainException>(() => CreateVenue(capacity));

        Assert.Contains("capacity", exception.Message);
    }

    [Fact]
    public void DefineLayout_numbers_seats_from_one_in_every_row()
    {
        var venue = CreateVenue(capacity: 20);

        venue.DefineLayout([Section("A", ("1", 5), ("2", 5)), Section("B", ("1", 5), ("2", 5))]);

        Assert.Equal(20, venue.Seats.Count);
        var rowA1 = venue.Seats.Where(s => s.Section == "A" && s.Row == "1").Select(s => s.Number);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, rowA1.Order());
    }

    [Fact]
    public void DefineLayout_rejects_a_seat_defined_twice()
    {
        var venue = CreateVenue();

        var exception = Assert.Throws<DomainException>(
            () => venue.DefineLayout([Section("A", ("1", 3), ("1", 2))]));

        Assert.Contains("A-1-1", exception.Message);
    }

    [Fact]
    public void DefineLayout_rejects_more_seats_than_capacity()
    {
        var venue = CreateVenue(capacity: 10);

        var exception = Assert.Throws<DomainException>(
            () => venue.DefineLayout([Section("A", ("1", 11))]));

        Assert.Contains("capacity is 10", exception.Message);
    }

    [Fact]
    public void DefineLayout_allows_exactly_the_capacity()
    {
        var venue = CreateVenue(capacity: 10);

        venue.DefineLayout([Section("A", ("1", 10))]);

        Assert.Equal(10, venue.Seats.Count);
    }

    [Fact]
    public void A_rejected_layout_keeps_the_previous_layout()
    {
        var venue = CreateVenue(capacity: 10);
        venue.DefineLayout([Section("A", ("1", 4))]);

        Assert.Throws<DomainException>(() => venue.DefineLayout([Section("B", ("1", 50))]));

        Assert.Equal(4, venue.Seats.Count);
        Assert.All(venue.Seats, seat => Assert.Equal("A", seat.Section));
    }

    [Fact]
    public void DefineLayout_replaces_the_previous_layout()
    {
        var venue = CreateVenue(capacity: 10);
        venue.DefineLayout([Section("A", ("1", 4))]);

        venue.DefineLayout([Section("B", ("1", 6))]);

        Assert.Equal(6, venue.Seats.Count);
        Assert.All(venue.Seats, seat => Assert.Equal("B", seat.Section));
    }

    [Fact]
    public void The_layout_cannot_change_while_an_event_at_the_venue_is_published_or_on_sale()
    {
        var venue = CreateVenue(capacity: 10);
        venue.DefineLayout([Section("A", ("1", 4))]);

        var exception = Assert.Throws<DomainException>(
            () => venue.DefineLayout([Section("B", ("1", 6))], hasPublishedEvents: true));

        Assert.Contains("published or on sale", exception.Message);
        Assert.All(venue.Seats, seat => Assert.Equal("A", seat.Section));
    }
}