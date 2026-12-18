using TixHub.Modules.Catalog.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class GateStaffTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static (Venue Venue, Event Event) CreateEvent()
    {
        var venue = Venue.Create(Guid.NewGuid(), "Cairo Stadium", "Nasr City", 10);
        venue.DefineLayout([new SectionLayout("A", [new RowLayout("1", 10)])]);

        var @event = Event.Create(venue, "Amr Diab Live", null, "Music", "Cairo", Now.AddDays(30), Now.AddDays(30).AddHours(3), Now);
        @event.DefineTicketCategories(venue, [new TicketCategoryInput("VIP", 100m, [new SeatSelector("A", null)])]);

        return (venue, @event);
    }

    [Fact]
    public void An_organizer_can_assign_gate_staff_to_an_event()
    {
        var (_, @event) = CreateEvent();
        var staffUserId = Guid.NewGuid();

        @event.AssignGateStaff(staffUserId, Now);

        Assert.Equal(staffUserId, Assert.Single(@event.GateStaff).StaffUserId);
    }

    [Fact]
    public void Assigning_the_same_person_twice_keeps_one_assignment()
    {
        var (_, @event) = CreateEvent();
        var staffUserId = Guid.NewGuid();

        @event.AssignGateStaff(staffUserId, Now);
        @event.AssignGateStaff(staffUserId, Now.AddMinutes(5));

        Assert.Single(@event.GateStaff);
    }

    [Fact]
    public void Gate_staff_cannot_be_assigned_after_the_event_started()
    {
        var (venue, @event) = CreateEvent();
        @event.Publish(venue, Now.AddDays(5));
        @event.OpenSales(Now.AddDays(5));
        @event.CloseSales(@event.StartsAtUtc);

        var exception = Assert.Throws<DomainException>(() => @event.AssignGateStaff(Guid.NewGuid(), @event.StartsAtUtc));

        Assert.Contains("Completed", exception.Message);
    }
}