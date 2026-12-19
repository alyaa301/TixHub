using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TixHub.Modules.Catalog.Contracts;
using TixHub.Modules.Catalog.Features.AssignGateStaff;
using TixHub.Modules.Catalog.Features.CreateEvent;
using TixHub.Modules.Catalog.Features.CreateVenue;
using TixHub.Modules.Catalog.Features.DefineTicketCategories;
using TixHub.Modules.Catalog.Features.DefineVenueLayout;
using TixHub.Modules.Catalog.Features.GetEventDetails;
using TixHub.Modules.Catalog.Features.GetSeatMap;
using TixHub.Modules.Catalog.Features.GetVenue;
using TixHub.Modules.Catalog.Features.ListEvents;
using TixHub.Modules.Catalog.Features.PublishEvent;
using TixHub.Modules.Catalog.Features.UpdateEventDetails;
using TixHub.Modules.Catalog.Infrastructure;

namespace TixHub.Modules.Catalog;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TixHub");

        services.AddDbContext<CatalogDbContext>(options =>

            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", CatalogDbContext.Schema)));
        services.AddSingleton(TimeProvider.System);
        services.AddHostedService<EventSalesScheduler>();
        services.AddScoped<ISeatCatalog, SeatCatalog>();
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogModule(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/catalog");

        CreateVenue.MapEndpoint(group);
        GetVenue.MapEndpoint(group);
        DefineVenueLayout.MapEndpoint(group);
        CreateEvent.MapEndpoint(group);
        DefineTicketCategories.MapEndpoint(group);
        PublishEvent.MapEndpoint(group);
        UpdateEventDetails.MapEndpoint(group);
        AssignGateStaff.MapEndpoint(group);
        ListEvents.MapEndpoint(group);
        GetEventDetails.MapEndpoint(group);
        GetSeatMap.MapEndpoint(group);

        return app;
    }

    public static async Task InitializeCatalogModuleAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        await db.Database.MigrateAsync();
    }
}