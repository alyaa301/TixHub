namespace TixHub.Modules.Catalog.Domain;

internal sealed record TicketCategoryInput(
    string Name,
    decimal Price,
    IReadOnlyList<SeatSelector> Covers,
    decimal? EarlyBirdPrice = null,
    DateTime? EarlyBirdEndsAtUtc = null);

internal sealed record SeatSelector(string Section, string? Row);