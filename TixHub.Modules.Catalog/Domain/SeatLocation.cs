namespace TixHub.Modules.Catalog.Domain;

internal sealed record SeatLocation(string Section, string Row, int Number)
{
    public override string ToString() => $"{Section}-{Row}-{Number}";
}