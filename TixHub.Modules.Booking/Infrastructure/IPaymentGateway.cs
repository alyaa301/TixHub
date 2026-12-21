namespace TixHub.Modules.Booking.Infrastructure;

internal enum GatewayOutcome
{
    Succeeded,
    Declined,
    Failed,
    Unknown
}

internal sealed record GatewayResult(GatewayOutcome Outcome, Guid? ReferenceId, string? Reason);

internal interface IPaymentGateway
{
    Task<GatewayResult> ChargeAsync(string idempotencyKey, Guid customerId, decimal amount, CancellationToken cancellationToken);

    Task<GatewayResult> RefundAsync(string idempotencyKey, Guid chargeId, decimal amount, CancellationToken cancellationToken);
}