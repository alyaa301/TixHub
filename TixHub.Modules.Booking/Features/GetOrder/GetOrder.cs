using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Booking.Features.GetOrder;

internal static class GetOrder
{
    public sealed record SeatItem(Guid SeatId, string Label, string TicketCategory, decimal Price);

    public sealed record Response(
        Guid OrderId,
        Guid EventId,
        string Status,
        decimal Total,
        DateTime CreatedAtUtc,
        DateTime ExpiresAtUtc,
        int SecondsLeft,
        IReadOnlyList<SeatItem> Seats);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/{orderId:guid}", Handle);
    }

    private static async Task<IResult> Handle(
        Guid orderId,
        ClaimsPrincipal principal,
        BookingDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == orderId && o.CustomerId == principal.GetUserId(), cancellationToken);

        if (order is null)
        {
            return Results.NotFound();
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        return Results.Ok(new Response(
            order.Id,
            order.EventId,
            order.Status.ToString(),
            order.Total,
            order.CreatedAtUtc,
            order.ExpiresAtUtc,
            (int)order.TimeLeft(nowUtc).TotalSeconds,
            order.Lines
                .OrderBy(l => l.SeatLabel)
                .Select(l => new SeatItem(l.SeatId, l.SeatLabel, l.TicketCategoryName, l.Price))
                .ToList()));
    }
}