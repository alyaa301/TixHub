using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Modules.Booking.Domain;

namespace TixHub.Modules.Booking.Infrastructure;

internal sealed class ReservationExpiryJob(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ReservationExpiryJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private const int BatchSize = 200;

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
                logger.LogError(exception, "The reservation expiry job failed; it will try again in {Interval}.", Interval);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var endedReservations = await db.Orders
            .Where(o => o.Status == OrderStatus.PendingPayment && o.ExpiresAtUtc <= nowUtc)
            .OrderBy(o => o.ExpiresAtUtc)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (endedReservations.Count == 0)
        {
            return;
        }

        var orderIds = endedReservations.Select(o => o.Id).ToList();
        var takenSeats = await db.TakenSeats
            .Where(t => orderIds.Contains(t.OrderId))
            .ToListAsync(cancellationToken);

        foreach (var order in endedReservations)
        {
            order.Expire(nowUtc);
        }

        db.TakenSeats.RemoveRange(takenSeats);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "{Orders} reservation(s) expired; {Seats} seat(s) are back on sale.",
            endedReservations.Count,
            takenSeats.Count);
    }
}