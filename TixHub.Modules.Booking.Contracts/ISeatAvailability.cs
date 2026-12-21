namespace TixHub.Modules.Booking.Contracts;

public interface ISeatAvailability
{
    Task<IReadOnlySet<Guid>> GetTakenSeatIdsAsync(Guid eventId, CancellationToken cancellationToken);
}