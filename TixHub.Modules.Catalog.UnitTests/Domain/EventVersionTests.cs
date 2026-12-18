using TixHub.Modules.Catalog.Domain;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class EventVersionTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static (Venue Venue, Event Event) CreateEvent()
    {
        var venue = Venue.Create(Guid.NewGuid(), "Cairo Stadium", "Nasr City", 10);
        venue.DefineLayout([new SectionLayout("A", [new RowLayout("1", 10)])]);

        var @event = Event.Create(venue, "Amr Diab Live", null, "Music", "Cairo", Now.AddDays(30), Now.AddDays(30).AddHours(3), Now);

        return (venue, @event);
    }

    [Fact]
    public void Every_change_gives_the_event_a_new_version()
    {
        var (venue, @event) = CreateEvent();

        void AssertNewVersion(Action change)
        {
            var before = @event.Version;
            change();
            Assert.NotEqual(before, @event.Version);
        }

        AssertNewVersion(() => @event.UpdateDetails("New Title", null, "Music", "Giza", Now.AddDays(30), Now.AddDays(30).AddHours(3), Now));
        AssertNewVersion(() => @event.DefineTicketCategories(venue, [new TicketCategoryInput("Regular", 100m, [new SeatSelector("A", null)])]));
        AssertNewVersion(() => @event.AssignGateStaff(Guid.NewGuid(), Now));
        AssertNewVersion(() => @event.Publish(venue, Now.AddDays(5)));
        AssertNewVersion(() => @event.OpenSales(Now.AddDays(5)));
        AssertNewVersion(() => @event.CloseSales(Now.AddDays(30)));
    }

    [Fact]
    public void Assigning_the_same_gate_staff_again_keeps_the_version()
    {
        var (_, @event) = CreateEvent();
        var staffUserId = Guid.NewGuid();
        @event.AssignGateStaff(staffUserId, Now);
        var before = @event.Version;

        @event.AssignGateStaff(staffUserId, Now);

        Assert.Equal(before, @event.Version);
    }
}