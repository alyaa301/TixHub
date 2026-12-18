using TixHub.Modules.Catalog.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class TicketCategoryTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static (Venue Venue, Event Event) CreateEventWithLayout()
    {
        var venue = Venue.Create(Guid.NewGuid(), "Cairo Stadium", "Nasr City", 20);
        venue.DefineLayout(
        [
            new SectionLayout("A", [new RowLayout("1", 5), new RowLayout("2", 5)]),
            new SectionLayout("B", [new RowLayout("1", 5), new RowLayout("2", 5)])
        ]);

        var @event = Event.Create(venue, "Amr Diab Live", null, "Music", "Cairo", Now.AddDays(30), Now.AddDays(30).AddHours(3), Now);

        return (venue, @event);
    }

    private static TicketCategoryInput Category(string name, decimal price, params SeatSelector[] covers) =>
        new(name, price, covers);

    [Fact]
    public void A_category_covers_a_whole_section_or_a_single_row()
    {
        var (venue, @event) = CreateEventWithLayout();

        @event.DefineTicketCategories(venue,
        [
            Category("VIP", 1500m, new SeatSelector("A", null)),
            Category("Regular", 500m, new SeatSelector("B", "1"))
        ]);

        Assert.Equal(10, @event.TicketCategories.Single(c => c.Name == "VIP").SeatIds.Count);
        Assert.Equal(5, @event.TicketCategories.Single(c => c.Name == "Regular").SeatIds.Count);
    }

    [Fact]
    public void A_seat_cannot_belong_to_two_categories()
    {
        var (venue, @event) = CreateEventWithLayout();

        var exception = Assert.Throws<DomainException>(() => @event.DefineTicketCategories(venue,
        [
            Category("VIP", 1500m, new SeatSelector("A", null)),
            Category("Front", 900m, new SeatSelector("A", "1"))
        ]));

        Assert.Contains("A-1-1", exception.Message);
    }

    [Fact]
    public void A_cover_that_matches_no_seats_is_rejected()
    {
        var (venue, @event) = CreateEventWithLayout();

        var exception = Assert.Throws<DomainException>(
            () => @event.DefineTicketCategories(venue, [Category("VIP", 1500m, new SeatSelector("Z", null))]));

        Assert.Contains("'Z'", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10.555)]
    public void Price_must_be_positive_with_at_most_two_decimals(decimal price)
    {
        var (venue, @event) = CreateEventWithLayout();

        Assert.Throws<DomainException>(
            () => @event.DefineTicketCategories(venue, [Category("VIP", price, new SeatSelector("A", null))]));
    }

    [Fact]
    public void A_rejected_definition_keeps_the_previous_categories()
    {
        var (venue, @event) = CreateEventWithLayout();
        @event.DefineTicketCategories(venue, [Category("VIP", 1500m, new SeatSelector("A", null))]);

        Assert.Throws<DomainException>(
            () => @event.DefineTicketCategories(venue, [Category("Cheap", 0m, new SeatSelector("B", null))]));

        Assert.Equal("VIP", Assert.Single(@event.TicketCategories).Name);
    }

    [Fact]
    public void The_early_bird_price_applies_only_before_its_end_date()
    {
        var (venue, @event) = CreateEventWithLayout();
        var earlyBirdEnds = Now.AddDays(10);

        @event.DefineTicketCategories(venue,
            [new TicketCategoryInput("VIP", 1500m, [new SeatSelector("A", null)], 1200m, earlyBirdEnds)]);

        var vip = @event.TicketCategories.Single();
        Assert.Equal(1200m, vip.PriceAt(earlyBirdEnds.AddMinutes(-1)));
        Assert.Equal(1500m, vip.PriceAt(earlyBirdEnds));
    }

    [Fact]
    public void Without_an_early_bird_offer_the_price_never_changes()
    {
        var (venue, @event) = CreateEventWithLayout();
        @event.DefineTicketCategories(venue, [Category("VIP", 1500m, new SeatSelector("A", null))]);

        Assert.Equal(1500m, @event.TicketCategories.Single().PriceAt(Now));
    }

    [Fact]
    public void An_early_bird_price_needs_an_end_date()
    {
        var (venue, @event) = CreateEventWithLayout();

        var exception = Assert.Throws<DomainException>(() => @event.DefineTicketCategories(venue,
            [new TicketCategoryInput("VIP", 1500m, [new SeatSelector("A", null)], 1200m, null)]));

        Assert.Contains("both a price and an end date", exception.Message);
    }

    [Fact]
    public void The_early_bird_price_must_be_lower_than_the_price()
    {
        var (venue, @event) = CreateEventWithLayout();

        var exception = Assert.Throws<DomainException>(() => @event.DefineTicketCategories(venue,
            [new TicketCategoryInput("VIP", 1500m, [new SeatSelector("A", null)], 1500m, Now.AddDays(10))]));

        Assert.Contains("lower than its price", exception.Message);
    }

    [Fact]
    public void The_early_bird_offer_must_end_before_the_event_starts()
    {
        var (venue, @event) = CreateEventWithLayout();

        var exception = Assert.Throws<DomainException>(() => @event.DefineTicketCategories(venue,
            [new TicketCategoryInput("VIP", 1500m, [new SeatSelector("A", null)], 1200m, @event.StartsAtUtc)]));

        Assert.Contains("before the event starts", exception.Message);
    }
}