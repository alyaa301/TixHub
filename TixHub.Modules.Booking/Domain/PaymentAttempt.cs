using TixHub.SharedKernel;

namespace TixHub.Modules.Booking.Domain;

internal sealed class PaymentAttempt
{
    public Guid Id { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public Guid? ChargeId { get; private set; }
    public Guid? RefundId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public string IdempotencyKey => $"charge-{Id}";
    public string RefundIdempotencyKey => $"refund-{Id}";

    private PaymentAttempt() { }

    internal PaymentAttempt(decimal amount, DateTime nowUtc)
    {
        Id = Guid.CreateVersion7();
        Amount = amount;
        Status = PaymentStatus.Pending;
        StartedAtUtc = nowUtc;
    }

    internal void Succeed(Guid chargeId, DateTime nowUtc)
    {
        EnsureStatus(PaymentStatus.Pending);
        Status = PaymentStatus.Succeeded;
        ChargeId = chargeId;
        CompletedAtUtc = nowUtc;
    }

    internal void SucceedTooLate(Guid chargeId, string reason, DateTime nowUtc)
    {
        EnsureStatus(PaymentStatus.Pending);
        Status = PaymentStatus.RefundPending;
        ChargeId = chargeId;
        Reason = reason;
        CompletedAtUtc = nowUtc;
    }

    internal void Fail(PaymentStatus outcome, string reason, DateTime nowUtc)
    {
        EnsureStatus(PaymentStatus.Pending);
        Status = outcome;
        Reason = reason;
        CompletedAtUtc = nowUtc;
    }

    internal void Refunded(Guid refundId)
    {
        EnsureStatus(PaymentStatus.RefundPending);
        Status = PaymentStatus.Refunded;
        RefundId = refundId;
    }

    private void EnsureStatus(PaymentStatus expected)
    {
        if (Status != expected)
        {
            throw new DomainException($"The payment is {Status}, not {expected}.");
        }
    }
}