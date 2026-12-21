
using TixHub.Api.Infrastructure;
using TixHub.Modules.Booking;
using TixHub.Modules.Catalog;
using TixHub.Modules.Identity;
namespace TixHub.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddOpenApi();
            builder.Services.AddHealthChecks();
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<DomainExceptionHandler>();
            builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
            builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
            builder.Services.AddIdentityModule(builder.Configuration);
            builder.Services.AddCatalogModule(builder.Configuration);
            builder.Services.AddBookingModule(builder.Configuration);

            var app = builder.Build();
            app.UseExceptionHandler();
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi().AllowAnonymous();
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapHealthChecks("/health").AllowAnonymous();
            app.MapIdentityModule();
            app.MapCatalogModule();
            app.MapBookingModule();
            await app.Services.InitializeIdentityModuleAsync();
            await app.Services.InitializeCatalogModuleAsync();
            await app.Services.InitializeBookingModuleAsync();
            app.Run();
        }
    }
}
