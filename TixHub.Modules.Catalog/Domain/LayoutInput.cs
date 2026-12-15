namespace TixHub.Modules.Catalog.Domain;

internal sealed record SectionLayout(string Name, IReadOnlyList<RowLayout> Rows);

internal sealed record RowLayout(string Name, int Seats);