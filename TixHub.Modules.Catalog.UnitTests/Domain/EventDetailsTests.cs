using TixHub.Modules.Catalog.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class EventDetailsTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartsAt = Now.AddDays(30);

    private static (Venue Venue, Event Event) CreateEventWithCategories(decimal? earlyBirdPrice = null, DateTime? earlyBirdEndsAt = null)
    {
        var venue = Venue.Create(Guid.NewGuid(), "Cairo Stadium", "Nasr City", 10);
        venue.DefineLayout([new SectionLayout("A", [new RowLayout("1", 10)])]);

        var @event = Event.Create(venue, "Amr Diab Live", null, "Music", "Cairo", StartsAt, StartsAt.AddHours(3), Now);
        @event.DefineTicketCategories(venue,
            [new TicketCategoryInput("VIP", 1500m, [new SeatSelector("A", null)], earlyBirdPrice, earlyBirdEndsAt)]);

        return (venue, @event);
    }

    private static void Update(Event @event, DateTime startsAt) =>
        @event.UpdateDetails("Amr Diab Live 2", "New date", "Music", "Alexandria", startsAt, startsAt.AddHours(3), Now);

    [Fact]
    public void A_draft_event_can_change_its_details()
    {
        var (_, @event) = CreateEventWithCategories();

        Update(@event, StartsAt.AddDays(7));

        Assert.Equal("Amr Diab Live 2", @event.Title);
        Assert.Equal("Alexandria", @event.City);
        Assert.Equal(StartsAt.AddDays(7), @event.StartsAtUtc);
    }

    [Fact]
    public void A_published_event_can_still_change_its_details()
    {
        var (venue, @event) = CreateEventWithCategories();
        @event.Publish(venue, Now.AddDays(5));

        Update(@event, StartsAt.AddDays(7));

        Assert.Equal("Alexandria", @event.City);
    }

    [Fact]
    public void Details_cannot_change_once_sales_are_open()
    {
        var (venue, @event) = CreateEventWithCategories();
        @event.Publish(venue, Now.AddDays(5));
        @event.OpenSales(Now.AddDays(5));

        var exception = Assert.Throws<DomainException>(() => Update(@event, StartsAt.AddDays(7)));

        Assert.Contains("cannot change once sales are open", exception.Message);
        Assert.Equal("Cairo", @event.City);
    }

    [Fact]
    public void The_event_cannot_move_to_start_before_sales_open()
    {
        var (venue, @event) = CreateEventWithCategories();
        @event.Publish(venue, Now.AddDays(5));

        var exception = Assert.Throws<DomainException>(() => Update(@event, Now.AddDays(4)));

        Assert.Contains("Sales open at", exception.Message);
        Assert.Equal(StartsAt, @event.StartsAtUtc);
    }

    [Fact]
    public void The_event_cannot_move_to_start_before_an_early_bird_offer_ends()
    {
        var (_, @event) = CreateEventWithCategories(1200m, Now.AddDays(10));

        var exception = Assert.Throws<DomainException>(() => Update(@event, Now.AddDays(9)));

        Assert.Contains("early-bird offer of 'VIP'", exception.Message);
    }

    [Fact]
    public void Updated_details_follow_the_same_rules_as_a_new_event()
    {
        var (_, @event) = CreateEventWithCategories();

        var exception = Assert.Throws<DomainException>(
            () => @event.UpdateDetails("Title", null, "Music", "Cairo", StartsAt, StartsAt.AddHours(-1), Now));

        Assert.Contains("end after it starts", exception.Message);
    }
}