using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace TixHub.Simulators.Payment;

internal static class Charges
{
    public sealed record Request(string CustomerReference, decimal Amount);

    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/charges", Create);
        app.MapGet("/charges", (PaymentLedger ledger) => Results.Ok(ledger.Charges));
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
                detail: "Send a unique Idempotency-Key header with every charge.");
        }

        if (string.IsNullOrWhiteSpace(request.CustomerReference) || request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount)
        {
            return Results.Problem(statusCode: 400, title: "Invalid charge",
                detail: "A customer reference and an amount above 0 with at most two decimals are required.");
        }

        var settings = options.Value;
        await Task.Delay(Random.Shared.Next(settings.MinDelayMs, settings.MaxDelayMs + 1), cancellationToken);

        var attempt = ledger.Charge(idempotencyKey, request.CustomerReference, request.Amount);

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
            Outcome.TechnicalError => Results.Problem(statusCode: 503, title: "Gateway error",
                detail: "Temporary technical problem. Nothing was charged; retry with the same Idempotency-Key."),
            Outcome.KeyReused => Results.Problem(statusCode: 422, title: "Idempotency-Key reused",
                detail: "This Idempotency-Key was already used for a different charge."),
            _ when attempt.Charge!.Status == PaymentStatus.Declined => Results.Json(attempt.Charge, statusCode: 402),
            _ => Results.Ok(attempt.Charge)
        };
    }
}