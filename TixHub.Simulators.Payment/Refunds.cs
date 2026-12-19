using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace TixHub.Simulators.Payment;

internal static class Refunds
{
    public sealed record Request(Guid ChargeId, decimal Amount);

    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/refunds", Create);
        app.MapGet("/refunds", (PaymentLedger ledger) => Results.Ok(ledger.Refunds));
    }

    private static async Task<IResult> Create(
        Request request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        PaymentLedger ledger,
        IOptions<SimulatorOptions> options,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Results.Problem(statusCode: 400, title: "Missing Idempotency-Key",
                detail: "Send a unique Idempotency-Key header with every refund.");
        }

        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount)
        {
            return Results.Problem(statusCode: 400, title: "Invalid refund",
                detail: "The amount must be above 0 with at most two decimals.");
        }

        var settings = options.Value;
        await Task.Delay(Random.Shared.Next(settings.MinDelayMs, settings.MaxDelayMs + 1), cancellationToken);

        var attempt = ledger.Refund(idempotencyKey, request.ChargeId, request.Amount);

        if (Random.Shared.NextDouble() < settings.TimeoutRate)
        {
            await Task.Delay(TimeSpan.FromSeconds(settings.TimeoutSeconds), cancellationToken);
        }

        if (attempt.Outcome == Outcome.Replayed)
        {
            response.Headers["Idempotent-Replayed"] = "true";
        }

        return attempt.Outcome switch
        {
            Outcome.UnknownCharge => Results.Problem(statusCode: 404, title: "Charge not found",
                detail: "There is no successful charge with this id."),
            Outcome.AmountTooHigh => Results.Problem(statusCode: 400, title: "Refund too large",
                detail: "The refund is more than what is left of the charge."),
            Outcome.TechnicalError => Results.Problem(statusCode: 503, title: "Gateway error",
                detail: "Temporary technical problem. Nothing was refunded; retry with the same Idempotency-Key."),
            Outcome.KeyReused => Results.Problem(statusCode: 422, title: "Idempotency-Key reused",
                detail: "This Idempotency-Key was already used for a different refund."),
            _ when attempt.Refund!.Status == PaymentStatus.Declined => Results.Json(attempt.Refund, statusCode: 402),
            _ => Results.Ok(attempt.Refund)
        };
    }
}