using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using TixHub.Modules.Booking.Infrastructure;
using TixHub.Modules.Identity.Contracts;

namespace TixHub.Modules.Booking.Features.ReleaseReservation;

internal static class ReleaseReservation
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/orders/{orderId:guid}/release", Handle);
    }

    private static async Task<IResult> Handle(
        Guid orderId,
        ClaimsPrincipal principal,
        BookingDbContext db,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .SingleOrDefaultAsync(o => o.Id == orderId && o.CustomerId == principal.GetUserId(), cancellationToken);

        if (order is null)
        {
            return Results.NotFound();
        }

        order.Release();

        var takenSeats = await db.TakenSeats
            .Where(t => t.OrderId == order.Id)
            .ToListAsync(cancellationToken);

        db.TakenSeats.RemoveRange(takenSeats);
        await db.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}