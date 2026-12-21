namespace TixHub.Modules.Booking.Infrastructure;

internal sealed class PaymentGatewayOptions
{
    public const string SectionName = "PaymentGateway";

    public string BaseUrl { get; set; } = "http://localhost:5101";
    public int TimeoutSeconds { get; set; } = 5;
}