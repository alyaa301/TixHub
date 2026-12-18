using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TixHub.Modules.Catalog.Infrastructure;

namespace TixHub.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ConcurrencyTests(TixHubApiFactory factory)
{
    [Fact]
    public async Task Two_changes_from_the_same_version_of_an_event_conflict()
    {
        var organizer = await TestData.CreateOrganizerAsync(factory);
        var venueId = await TestData.CreateVenueWithSeatsAsync(organizer);
        var eventId = await TestData.CreateEventAsync(organizer, venueId, "Cairo");

        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();
        var firstDb = firstScope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        var first = await firstDb.Events.SingleAsync(e => e.Id == eventId);
        var second = await secondDb.Events.Include(e => e.GateStaff).SingleAsync(e => e.Id == eventId);

        var startsAt = DateTime.UtcNow.AddDays(40);
        first.UpdateDetails("New Title", null, "Music", "Giza", startsAt, startsAt.AddHours(3), DateTime.UtcNow);
        await firstDb.SaveChangesAsync();

        second.AssignGateStaff(Guid.NewGuid(), DateTime.UtcNow);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
    }
}