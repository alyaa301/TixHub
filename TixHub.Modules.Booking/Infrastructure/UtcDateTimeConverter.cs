using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TixHub.Modules.Booking.Infrastructure;

// SQL Server's datetime2 does not store the kind; every DateTime in this module is UTC.
internal sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));