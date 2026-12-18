using Microsoft.Extensions.Options;

namespace TixHub.Simulators.Payment;

internal enum PaymentStatus { Succeeded, Declined }

internal sealed record Charge(
    Guid ChargeId,
    string CustomerReference,
    decimal Amount,
    PaymentStatus Status,
    string? DeclineReason,
    DateTime CreatedAtUtc);

internal sealed record Refund(
    Guid RefundId,
    Guid ChargeId,
    decimal Amount,
    PaymentStatus Status,
    string? DeclineReason,
    DateTime CreatedAtUtc);

internal enum Outcome { Recorded, Replayed, TechnicalError, KeyReused, UnknownCharge, AmountTooHigh }

internal sealed record ChargeAttempt(Outcome Outcome, Charge? Charge);

internal sealed record RefundAttempt(Outcome Outcome, Refund? Refund);

internal sealed class PaymentLedger(IOptions<SimulatorOptions> options)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Charge> _chargesByKey = [];

    private readonly List<Charge> _charges = [];
    private readonly Dictionary<string, Refund> _refundsByKey = [];
    private readonly List<Refund> _refunds = [];

    public IReadOnlyList<Charge> Charges
    {
        get
        {
            lock (_lock)
            {
                return _charges.ToList();
            }
        }
    }
    public IReadOnlyList<Refund> Refunds
    {
        get
        {
            lock (_lock)
            {
                return _refunds.ToList();
            }
        }
    }

    public ChargeAttempt Charge(string idempotencyKey, string customerReference, decimal amount)
    {
        lock (_lock)
        {
            if (_chargesByKey.TryGetValue(idempotencyKey, out var existing))
            {
                var sameRequest = existing.CustomerReference == customerReference && existing.Amount == amount;
                return new ChargeAttempt(sameRequest ? Outcome.Replayed : Outcome.KeyReused, existing);
            }

            var roll = Random.Shared.NextDouble();
            if (roll < options.Value.ErrorRate)
            {
                return new ChargeAttempt(Outcome.TechnicalError, null);
            }

            var declined = roll < options.Value.ErrorRate + options.Value.DeclineRate;
            var charge = new Charge(
                Guid.NewGuid(),
                customerReference,
                amount,
                declined ? PaymentStatus.Declined : PaymentStatus.Succeeded,
                declined ? "The card was declined." : null,
                DateTime.UtcNow);

            _chargesByKey[idempotencyKey] = charge;
            _charges.Add(charge);

            return new ChargeAttempt(Outcome.Recorded, charge);
        }
    }

    public RefundAttempt Refund(string idempotencyKey, Guid chargeId, decimal amount)
    {
        lock (_lock)
        {
            if (_refundsByKey.TryGetValue(idempotencyKey, out var existing))
            {
                var sameRequest = existing.ChargeId == chargeId && existing.Amount == amount;
                return new RefundAttempt(sameRequest ? Outcome.Replayed : Outcome.KeyReused, existing);
            }

            var charge = _charges.FirstOrDefault(c => c.ChargeId == chargeId && c.Status == PaymentStatus.Succeeded);
            if (charge is null)
            {
                return new RefundAttempt(Outcome.UnknownCharge, null);
            }

            var alreadyRefunded = _refunds
                .Where(r => r.ChargeId == chargeId && r.Status == PaymentStatus.Succeeded)
                .Sum(r => r.Amount);
            if (amount > charge.Amount - alreadyRefunded)
            {
                return new RefundAttempt(Outcome.AmountTooHigh, null);
            }

            var roll = Random.Shared.NextDouble();
            if (roll < options.Value.ErrorRate)
            {
                return new RefundAttempt(Outcome.TechnicalError, null);
            }

            var declined = roll < options.Value.ErrorRate + options.Value.DeclineRate;
            var refund = new Refund(
                Guid.NewGuid(),
                chargeId,
                amount,
                declined ? PaymentStatus.Declined : PaymentStatus.Succeeded,
                declined ? "The refund was declined." : null,
                DateTime.UtcNow);

            _refundsByKey[idempotencyKey] = refund;
            _refunds.Add(refund);

            return new RefundAttempt(Outcome.Recorded, refund);
        }
    }
}