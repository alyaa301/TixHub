using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TixHub.Modules.Booking.Infrastructure;

namespace TixHub.Modules.Booking.UnitTests.Infrastructure;

public class PaymentGatewayClientTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();

    [Fact]
    public async Task A_successful_charge_returns_the_charge_id()
    {
        var chargeId = Guid.NewGuid();
        var gateway = new StubGateway(HttpStatusCode.OK, $$"""{"chargeId":"{{chargeId}}","status":"Succeeded"}""");

        var result = await gateway.Client.ChargeAsync("key-1", CustomerId, 150.00m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Succeeded, result.Outcome);
        Assert.Equal(chargeId, result.ReferenceId);
    }

    [Fact]
    public async Task The_charge_is_sent_with_the_idempotency_key_and_the_amount()
    {
        var gateway = new StubGateway(HttpStatusCode.OK, $$"""{"chargeId":"{{Guid.NewGuid()}}"}""");

        await gateway.Client.ChargeAsync("key-1", CustomerId, 150.50m, CancellationToken.None);

        Assert.Equal("key-1", gateway.LastRequest!.Headers.GetValues("Idempotency-Key").Single());
        Assert.Equal("/charges", gateway.LastRequest.RequestUri!.AbsolutePath);
        Assert.Contains("150.50", gateway.LastBody);
    }

    [Fact]
    public async Task A_declined_charge_returns_the_reason()
    {
        var gateway = new StubGateway(HttpStatusCode.PaymentRequired, """{"status":"Declined","declineReason":"The card was declined."}""");

        var result = await gateway.Client.ChargeAsync("key-1", CustomerId, 150m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Declined, result.Outcome);
        Assert.Equal("The card was declined.", result.Reason);
    }

    [Fact]
    public async Task A_temporary_gateway_error_means_nothing_was_charged()
    {
        var gateway = new StubGateway(HttpStatusCode.ServiceUnavailable, "{}");

        var result = await gateway.Client.ChargeAsync("key-1", CustomerId, 150m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Failed, result.Outcome);
    }

    [Fact]
    public async Task Another_server_error_leaves_the_result_unknown()
    {
        var gateway = new StubGateway(HttpStatusCode.InternalServerError, "{}");

        var result = await gateway.Client.ChargeAsync("key-1", CustomerId, 150m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Unknown, result.Outcome);
    }

    [Fact]
    public async Task A_key_already_used_for_another_request_leaves_the_result_unknown()
    {
        var gateway = new StubGateway(HttpStatusCode.UnprocessableEntity, "{}");

        var result = await gateway.Client.ChargeAsync("key-1", CustomerId, 150m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Unknown, result.Outcome);
    }

    [Fact]
    public async Task No_answer_in_time_leaves_the_result_unknown()
    {
        var gateway = new StubGateway(hangs: true);

        var result = await gateway.Client.ChargeAsync("key-1", CustomerId, 150m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Unknown, result.Outcome);
    }

    [Fact]
    public async Task When_the_caller_gives_up_the_call_is_cancelled_not_unknown()
    {
        var gateway = new StubGateway(hangs: true);
        using var callerGivesUp = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            gateway.Client.ChargeAsync("key-1", CustomerId, 150m, callerGivesUp.Token));
    }

    [Fact]
    public async Task A_successful_refund_returns_the_refund_id()
    {
        var chargeId = Guid.NewGuid();
        var refundId = Guid.NewGuid();
        var gateway = new StubGateway(HttpStatusCode.OK, $$"""{"refundId":"{{refundId}}","chargeId":"{{chargeId}}"}""");

        var result = await gateway.Client.RefundAsync("refund-1", chargeId, 150m, CancellationToken.None);

        Assert.Equal(GatewayOutcome.Succeeded, result.Outcome);
        Assert.Equal(refundId, result.ReferenceId);
        Assert.Equal("/refunds", gateway.LastRequest!.RequestUri!.AbsolutePath);
    }

    private sealed class StubGateway : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;
        private readonly bool _hangs;

        public StubGateway(HttpStatusCode status = HttpStatusCode.OK, string body = "{}", bool hangs = false)
        {
            _status = status;
            _body = body;
            _hangs = hangs;

            var http = new HttpClient(this)
            {
                BaseAddress = new Uri("http://gateway.test"),
                Timeout = TimeSpan.FromMilliseconds(500)
            };
            Client = new PaymentGatewayClient(http, NullLogger<PaymentGatewayClient>.Instance);
        }

        public PaymentGatewayClient Client { get; }
        public HttpRequestMessage? LastRequest { get; private set; }
        public string LastBody { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);

            if (_hangs)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };
        }
    }
}