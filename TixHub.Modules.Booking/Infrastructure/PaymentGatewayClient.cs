using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace TixHub.Modules.Booking.Infrastructure;

internal sealed class PaymentGatewayClient(HttpClient http, ILogger<PaymentGatewayClient> logger) : IPaymentGateway
{
    private sealed record Reply(Guid ChargeId, Guid RefundId, string? DeclineReason);

    public async Task<GatewayResult> ChargeAsync(string idempotencyKey, Guid customerId, decimal amount, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "charges")
        {
            Content = JsonContent.Create(new { CustomerReference = customerId.ToString(), Amount = amount })
        };

        return await SendAsync(request, idempotencyKey, reply => reply.ChargeId, cancellationToken);
    }

    public async Task<GatewayResult> RefundAsync(string idempotencyKey, Guid chargeId, decimal amount, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "refunds")
        {
            Content = JsonContent.Create(new { ChargeId = chargeId, Amount = amount })
        };

        return await SendAsync(request, idempotencyKey, reply => reply.RefundId, cancellationToken);
    }

    private async Task<GatewayResult> SendAsync(
        HttpRequestMessage request,
        string idempotencyKey,
        Func<Reply, Guid> referenceOf,
        CancellationToken cancellationToken)
    {
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);

            switch (response.StatusCode)
            {
                case HttpStatusCode.OK:
                    var accepted = await response.Content.ReadFromJsonAsync<Reply>(cancellationToken);
                    return new GatewayResult(GatewayOutcome.Succeeded, referenceOf(accepted!), null);

                case HttpStatusCode.PaymentRequired:
                    var declined = await response.Content.ReadFromJsonAsync<Reply>(cancellationToken);
                    return new GatewayResult(GatewayOutcome.Declined, null, declined?.DeclineReason ?? "The payment was declined.");

                case HttpStatusCode.ServiceUnavailable:
                    return new GatewayResult(GatewayOutcome.Failed, null,
                        "The payment gateway had a temporary problem. Nothing was charged.");

                case HttpStatusCode.UnprocessableEntity:
                    logger.LogError("The payment gateway already used {IdempotencyKey} for a different request.", idempotencyKey);
                    return new GatewayResult(GatewayOutcome.Unknown, null, null);

                case >= HttpStatusCode.InternalServerError:
                    logger.LogWarning("The payment gateway answered {StatusCode} for {IdempotencyKey}; the result is unknown.",
                        (int)response.StatusCode, idempotencyKey);
                    return new GatewayResult(GatewayOutcome.Unknown, null, null);

                default:
                    logger.LogError("The payment gateway rejected {IdempotencyKey} with {StatusCode}.",
                        idempotencyKey, (int)response.StatusCode);
                    return new GatewayResult(GatewayOutcome.Failed, null, "The payment gateway rejected the request.");
            }
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TaskCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "No answer from the payment gateway for {IdempotencyKey}; the result is unknown.",
                idempotencyKey);
            return new GatewayResult(GatewayOutcome.Unknown, null, null);
        }
    }
}