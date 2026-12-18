using TixHub.Modules.Catalog.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class EventLifecycleTests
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

    private static TicketCategoryInput Category(string name, params SeatSelector[] covers) =>
        new(name, 100m, covers);

    private static (Venue Venue, Event Event) CreateEventReadyToPublish()
    {
        var (venue, @event) = CreateEventWithLayout();
        @event.DefineTicketCategories(venue,
        [
            Category("VIP", new SeatSelector("A", null)),
            Category("Regular", new SeatSelector("B", null))
        ]);

        return (venue, @event);
    }

    [Theory]
    [InlineData("Draft", "Published", true)]
    [InlineData("Published", "OnSale", true)]
    [InlineData("OnSale", "SoldOut", true)]
    [InlineData("SoldOut", "OnSale", true)]
    [InlineData("OnSale", "Completed", true)]
    [InlineData("SoldOut", "Completed", true)]
    [InlineData("Draft", "Cancelled", true)]
    [InlineData("Published", "Cancelled", true)]
    [InlineData("OnSale", "Cancelled", true)]
    [InlineData("SoldOut", "Cancelled", true)]
    [InlineData("Draft", "OnSale", false)]
    [InlineData("Published", "Draft", false)]
    [InlineData("Completed", "Cancelled", false)]
    [InlineData("Cancelled", "Published", false)]
    [InlineData("Completed", "OnSale", false)]
    public void Only_the_transitions_in_the_SRS_are_allowed(string from, string to, bool allowed)
    {
        Assert.Equal(allowed, Event.CanMove(Enum.Parse<EventStatus>(from), Enum.Parse<EventStatus>(to)));
    }

    [Fact]
    public void Publishing_moves_a_draft_to_published_with_the_sales_open_time()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        var salesOpenAt = Now.AddDays(5);

        @event.Publish(venue, salesOpenAt);

        Assert.Equal(EventStatus.Published, @event.Status);
        Assert.Equal(salesOpenAt, @event.SalesOpenAtUtc);
    }

    [Fact]
    public void An_event_cannot_be_published_while_a_seat_has_no_category()
    {
        var (venue, @event) = CreateEventWithLayout();
        @event.DefineTicketCategories(venue, [Category("VIP", new SeatSelector("A", null))]);

        var exception = Assert.Throws<DomainException>(() => @event.Publish(venue, Now.AddDays(5)));

        Assert.Contains("10 seat(s) have no ticket category", exception.Message);
        Assert.Equal(EventStatus.Draft, @event.Status);
    }

    [Fact]
    public void An_event_without_ticket_categories_cannot_be_published()
    {
        var (venue, @event) = CreateEventWithLayout();

        var exception = Assert.Throws<DomainException>(() => @event.Publish(venue, Now.AddDays(5)));

        Assert.Contains("ticket categories", exception.Message);
    }

    [Fact]
    public void Publishing_twice_is_rejected_with_a_clear_reason()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        @event.Publish(venue, Now.AddDays(5));

        var exception = Assert.Throws<DomainException>(() => @event.Publish(venue, Now.AddDays(6)));

        Assert.Equal("An event cannot move from Published to Published.", exception.Message);
    }

    [Fact]
    public void Sales_must_open_before_the_event_starts()
    {
        var (venue, @event) = CreateEventReadyToPublish();

        var exception = Assert.Throws<DomainException>(() => @event.Publish(venue, @event.StartsAtUtc));

        Assert.Contains("before the event starts", exception.Message);
    }

    [Fact]
    public void A_published_event_cannot_leave_seats_without_a_category()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        @event.Publish(venue, Now.AddDays(5));

        var exception = Assert.Throws<DomainException>(
            () => @event.DefineTicketCategories(venue, [Category("VIP", new SeatSelector("A", null))]));

        Assert.Contains("have no ticket category", exception.Message);
        Assert.Equal(2, @event.TicketCategories.Count);
    }

    [Fact]
    public void Sales_open_at_the_scheduled_time()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        var salesOpenAt = Now.AddDays(5);
        @event.Publish(venue, salesOpenAt);

        @event.OpenSales(salesOpenAt);

        Assert.Equal(EventStatus.OnSale, @event.Status);
    }

    [Fact]
    public void Sales_cannot_open_before_the_scheduled_time()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        var salesOpenAt = Now.AddDays(5);
        @event.Publish(venue, salesOpenAt);

        Assert.Throws<DomainException>(() => @event.OpenSales(salesOpenAt.AddMinutes(-1)));
        Assert.Equal(EventStatus.Published, @event.Status);
    }

    [Fact]
    public void Sales_of_a_draft_event_cannot_open()
    {
        var (_, @event) = CreateEventReadyToPublish();

        var exception = Assert.Throws<DomainException>(() => @event.OpenSales(Now.AddDays(5)));

        Assert.Equal("An event cannot move from Draft to OnSale.", exception.Message);
    }

    [Fact]
    public void Prices_cannot_change_once_sales_are_open()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        @event.Publish(venue, Now.AddDays(5));
        @event.OpenSales(Now.AddDays(5));

        var exception = Assert.Throws<DomainException>(() => @event.DefineTicketCategories(venue,
        [
            Category("VIP", new SeatSelector("A", null)),
            Category("Regular", new SeatSelector("B", null))
        ]));

        Assert.Contains("cannot change while the event is OnSale", exception.Message);
    }

    [Fact]
    public void Sales_close_when_the_event_starts()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        @event.Publish(venue, Now.AddDays(5));
        @event.OpenSales(Now.AddDays(5));

        @event.CloseSales(@event.StartsAtUtc);

        Assert.Equal(EventStatus.Completed, @event.Status);
    }

    [Fact]
    public void Sales_cannot_close_before_the_event_starts()
    {
        var (venue, @event) = CreateEventReadyToPublish();
        @event.Publish(venue, Now.AddDays(5));
        @event.OpenSales(Now.AddDays(5));

        Assert.Throws<DomainException>(() => @event.CloseSales(@event.StartsAtUtc.AddMinutes(-1)));
        Assert.Equal(EventStatus.OnSale, @event.Status);
    }
}