namespace TixHub.Modules.Catalog.Domain;

internal sealed class TicketCategory
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }
    public decimal? EarlyBirdPrice { get; private set; }
    public DateTime? EarlyBirdEndsAtUtc { get; private set; }
    public IReadOnlyList<Guid> SeatIds { get; private set; } = [];

    private TicketCategory() { }

    internal TicketCategory(
        string name,
        decimal price,
        decimal? earlyBirdPrice,
        DateTime? earlyBirdEndsAtUtc,
        IReadOnlyList<Guid> seatIds)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Price = price;
        EarlyBirdPrice = earlyBirdPrice;
        EarlyBirdEndsAtUtc = earlyBirdEndsAtUtc;
        SeatIds = seatIds;
    }

    public decimal PriceAt(DateTime reservedAtUtc) =>
        EarlyBirdPrice is not null && reservedAtUtc < EarlyBirdEndsAtUtc
            ? EarlyBirdPrice.Value
            : Price;
}