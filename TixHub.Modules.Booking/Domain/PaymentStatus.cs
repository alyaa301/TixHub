namespace TixHub.Modules.Booking.Domain;

internal enum PaymentStatus
{
    Pending,
    Succeeded,
    Declined,
    Failed,
    RefundPending,
    Refunded
}