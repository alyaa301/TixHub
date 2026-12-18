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

internal enum Outcome { Recorded, Replayed, TechnicalError, KeyReused }

internal sealed record ChargeAttempt(Outcome Outcome, Charge? Charge);

internal sealed class PaymentLedger(IOptions<SimulatorOptions> options)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Charge> _chargesByKey = [];
    private readonly List<Charge> _charges = [];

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
}