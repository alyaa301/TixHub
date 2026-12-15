namespace TixHub.Modules.Catalog.Domain;

internal sealed record TicketCategoryInput(string Name, decimal Price, IReadOnlyList<SeatSelector> Covers);

internal sealed record SeatSelector(string Section, string? Row);