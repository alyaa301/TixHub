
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
            builder.Services.AddIdentityModule(builder.Configuration);

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi().AllowAnonymous();
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapHealthChecks("/health").AllowAnonymous();
            app.MapIdentityModule();

            await app.Services.InitializeIdentityModuleAsync();

            app.Run();
        }
    }
}
