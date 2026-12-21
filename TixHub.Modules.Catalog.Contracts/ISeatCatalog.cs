namespace TixHub.Modules.Catalog.Contracts;

public interface ISeatCatalog
{
    Task<SeatsForSale?> GetSeatsForSaleAsync(
        Guid eventId,
        IReadOnlyCollection<Guid> seatIds,
        DateTime reservedAtUtc,
        CancellationToken cancellationToken);
}

public sealed record SeatsForSale(Guid EventId, bool IsOnSale, string Status, IReadOnlyList<SeatForSale> Seats);

public sealed record SeatForSale(Guid SeatId, string Label, Guid TicketCategoryId, string TicketCategoryName, decimal Price);