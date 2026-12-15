using TixHub.Modules.Catalog.Domain;
using TixHub.SharedKernel;

namespace TixHub.Modules.Catalog.UnitTests.Domain;

public class EventTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly Venue Venue = Venue.Create(Guid.NewGuid(), "Cairo Stadium", "Nasr City", 20);

    private static Event CreateEvent(DateTime startsAtUtc, DateTime endsAtUtc) =>
        Event.Create(Venue, "Amr Diab Live", "Summer concert", "Music", "Cairo", startsAtUtc, endsAtUtc, Now);

    [Fact]
    public void A_new_event_starts_as_draft_at_the_organizers_venue()
    {
        var @event = CreateEvent(Now.AddDays(30), Now.AddDays(30).AddHours(3));

        Assert.Equal(EventStatus.Draft, @event.Status);
        Assert.Equal(Venue.Id, @event.VenueId);
        Assert.Equal(Venue.OrganizerId, @event.OrganizerId);
    }

    [Fact]
    public void Create_rejects_an_event_that_ends_before_it_starts()
    {
        var exception = Assert.Throws<DomainException>(
            () => CreateEvent(Now.AddDays(30), Now.AddDays(30).AddHours(-1)));

        Assert.Contains("end after it starts", exception.Message);
    }

    [Fact]
    public void Create_rejects_an_event_in_the_past()
    {
        var exception = Assert.Throws<DomainException>(
            () => CreateEvent(Now.AddDays(-1), Now.AddDays(-1).AddHours(3)));

        Assert.Contains("future", exception.Message);
    }
}