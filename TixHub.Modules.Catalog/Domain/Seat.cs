namespace TixHub.Modules.Catalog.Domain;

internal sealed class Seat
{
    public Guid Id { get; private set; }
    public string Section { get; private set; } = null!;
    public string Row { get; private set; } = null!;
    public int Number { get; private set; }

    public SeatLocation Location => new(Section, Row, Number);

    private Seat() { }

    internal Seat(SeatLocation location)
    {
        Id = Guid.CreateVersion7();
        Section = location.Section;
        Row = location.Row;
        Number = location.Number;
    }
}