namespace TixHub.Modules.Catalog.Domain;

internal sealed class TicketCategory
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }
    public IReadOnlyList<Guid> SeatIds { get; private set; } = [];

    private TicketCategory() { }

    internal TicketCategory(string name, decimal price, IReadOnlyList<Guid> seatIds)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Price = price;
        SeatIds = seatIds;
    }
}