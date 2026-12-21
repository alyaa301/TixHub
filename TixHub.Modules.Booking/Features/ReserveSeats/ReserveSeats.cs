using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Domain;
using TixHub.Modules.Booking.Infrastructure;
using TixHub.Modules.Catalog.Contracts;
using TixHub.Modules.Identity.Contracts;
using TixHub.SharedKernel;

namespace TixHub.Modules.Booking.Features.ReserveSeats;

internal static class ReserveSeats
{
    public sealed record Request(Guid EventId, IReadOnlyList<Guid>? SeatIds);

    public sealed record SeatItem(Guid SeatId, string Label, string TicketCategory, decimal Price);

    public sealed record Response(
        Guid OrderId,
        Guid EventId,
        string Status,
        decimal Total,
        DateTime ExpiresAtUtc,
        int SecondsLeft,
        IReadOnlyList<SeatItem> Seats);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", Handle)
            .RequireAuthorization(policy => policy.RequireRole(Role.Customer));
    }

    private static async Task<IResult> Handle(
        Request request,
        ClaimsPrincipal principal,
        BookingDbContext db,
        ISeatCatalog seatCatalog,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var customerId = principal.GetUserId();
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var seatIds = request.SeatIds ?? [];

        var catalog = await seatCatalog.GetSeatsForSaleAsync(request.EventId, seatIds, nowUtc, cancellationToken);

        if (catalog is null)
        {
            return Results.NotFound();
        }

        if (!catalog.IsOnSale)
        {
            throw new DomainException($"Tickets for this event are not on sale (the event is {catalog.Status}).");
        }

        var seatsById = catalog.Seats.ToDictionary(s => s.SeatId);
        var unknownSeatIds = seatIds.Where(id => !seatsById.ContainsKey(id)).Distinct().ToList();

        if (unknownSeatIds.Count > 0)
        {
            throw new DomainException($"These seats are not part of this event: {string.Join(", ", unknownSeatIds)}.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // BR-3: one reservation at a time per customer and event, even across API instances.
        await LockCustomerAsync(db, customerId, request.EventId, cancellationToken);
        // NFR-3: a reservation that ended a moment ago frees its seats now, without waiting for the expiry job.
        var endedReservations = await db.Orders
            .Where(o => o.Status == OrderStatus.PendingPayment && o.ExpiresAtUtc <= nowUtc)
            .Where(o => db.TakenSeats.Any(t => t.OrderId == o.Id && t.EventId == request.EventId && seatIds.Contains(t.SeatId)))
            .ToListAsync(cancellationToken);

        if (endedReservations.Count > 0)
        {
            await ReservationExpiry.ExpireAsync(db, endedReservations, nowUtc, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
        var takenSeatIds = await db.TakenSeats
            .Where(t => t.EventId == request.EventId && seatIds.Contains(t.SeatId))
            .Select(t => t.SeatId)
            .ToListAsync(cancellationToken);

        if (takenSeatIds.Count > 0)
        {
            return SeatsUnavailable(takenSeatIds, seatsById);
        }

        var seatsAlreadyHeld = await db.Orders
            .Where(o => o.CustomerId == customerId && o.EventId == request.EventId)
            .Where(o => o.Status == OrderStatus.Confirmed
                     || (o.Status == OrderStatus.PendingPayment && o.ExpiresAtUtc > nowUtc))
            .SumAsync(o => o.Lines.Count, cancellationToken);

        var reservedSeats = seatIds
            .Select(id => seatsById[id])
            .Select(s => new ReservedSeat(s.SeatId, s.Label, s.TicketCategoryId, s.TicketCategoryName, s.Price))
            .ToList();

        var order = Order.Reserve(customerId, request.EventId, reservedSeats, seatsAlreadyHeld, nowUtc);

        db.Orders.Add(order);
        db.TakenSeats.AddRange(order.Lines.Select(line => new TakenSeat(order.EventId, line.SeatId, order.Id)));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsSeatAlreadyTaken(exception))
        {
            // BR-1: another customer took one of the seats a moment ago; the primary key of TakenSeats refused it.
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();

            var takenNow = await db.TakenSeats
                .Where(t => t.EventId == request.EventId && seatIds.Contains(t.SeatId))
                .Select(t => t.SeatId)
                .ToListAsync(cancellationToken);

            return SeatsUnavailable(takenNow, seatsById);
        }

        return Results.Created($"/api/booking/orders/{order.Id}", ToResponse(order, nowUtc));
    }

    private static Task LockCustomerAsync(
        BookingDbContext db,
        Guid customerId,
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var resource = $"booking:{customerId}:{eventId}";

        return db.Database.ExecuteSqlAsync(
            $"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 50001, 'Another reservation of this customer is still running.', 1;
            """,
            cancellationToken);
    }

    private static bool IsSeatAlreadyTaken(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2627 or 1205 };

    private static IResult SeatsUnavailable(IReadOnlyList<Guid> seatIds, Dictionary<Guid, SeatForSale> seatsById)
    {
        var seats = seatIds
            .Select(id => new { seatId = id, label = seatsById[id].Label })
            .OrderBy(s => s.label)
            .ToList();

        return Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Seats not available",
            detail: $"These seats are already taken: {string.Join(", ", seats.Select(s => s.label))}. Nothing was reserved.",
            extensions: new Dictionary<string, object?> { ["unavailableSeats"] = seats });
    }

    private static Response ToResponse(Order order, DateTime nowUtc) =>
        new(
            order.Id,
            order.EventId,
            order.Status.ToString(),
            order.Total,
            order.ExpiresAtUtc,
            (int)order.TimeLeft(nowUtc).TotalSeconds,
            order.Lines
                .Select(l => new SeatItem(l.SeatId, l.SeatLabel, l.TicketCategoryName, l.Price))
                .ToList());
}