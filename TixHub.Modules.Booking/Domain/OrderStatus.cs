namespace TixHub.Modules.Booking.Domain;

internal enum OrderStatus
{
    PendingPayment,
    Confirmed,
    Cancelled,
    Refunded,
    Expired
}