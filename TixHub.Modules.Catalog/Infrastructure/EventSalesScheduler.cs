using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Modules.Catalog.Domain;

namespace TixHub.Modules.Catalog.Infrastructure;

internal sealed class EventSalesScheduler(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<EventSalesScheduler> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "The event sales scheduler failed; it will try again in {Interval}.", Interval);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var eventsToOpen = await db.Events
            .Where(e => e.Status == EventStatus.Published && e.SalesOpenAtUtc <= nowUtc)
            .ToListAsync(cancellationToken);

        foreach (var @event in eventsToOpen)
        {
            @event.OpenSales(nowUtc);
            logger.LogInformation("Sales opened for event {EventId} ({Title}).", @event.Id, @event.Title);
        }

        await db.SaveChangesAsync(cancellationToken);

        var eventsToClose = await db.Events
            .Where(e => (e.Status == EventStatus.OnSale || e.Status == EventStatus.SoldOut) && e.StartsAtUtc <= nowUtc)
            .ToListAsync(cancellationToken);

        foreach (var @event in eventsToClose)
        {
            @event.CloseSales(nowUtc);
            logger.LogInformation("Sales closed for event {EventId} ({Title}): the event has started.", @event.Id, @event.Title);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}