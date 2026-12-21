using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TixHub.Modules.Booking.Contracts;
using TixHub.Modules.Booking.Features.GetOrder;
using TixHub.Modules.Booking.Features.ReleaseReservation;
using TixHub.Modules.Booking.Features.ReserveSeats;
using TixHub.Modules.Booking.Infrastructure;

namespace TixHub.Modules.Booking;

public static class BookingModule
{
    public static IServiceCollection AddBookingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TixHub");

        services.AddDbContext<BookingDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", BookingDbContext.Schema)));
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<ReservationExpiryJob>();
        services.AddScoped<ISeatAvailability, SeatAvailability>();

        services.AddOptions<PaymentGatewayOptions>().BindConfiguration(PaymentGatewayOptions.SectionName);
        services.AddHttpClient<IPaymentGateway, PaymentGatewayClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<PaymentGatewayOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        return services;
    }

    public static IEndpointRouteBuilder MapBookingModule(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/booking");
        ReserveSeats.MapEndpoint(group);
        GetOrder.MapEndpoint(group);
        ReleaseReservation.MapEndpoint(group);

        return app;
    }

    public static async Task InitializeBookingModuleAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        await db.Database.MigrateAsync();
    }
}