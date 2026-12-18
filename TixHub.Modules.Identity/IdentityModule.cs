using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TixHub.Modules.Identity.Contracts;
using TixHub.Modules.Identity.Domain;
using TixHub.Modules.Identity.Features.GetCurrentUser;
using TixHub.Modules.Identity.Features.GrantRole;
using TixHub.Modules.Identity.Features.Login;
using TixHub.Modules.Identity.Features.Register;
using TixHub.Modules.Identity.Infrastructure;

namespace TixHub.Modules.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TixHub");

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", IdentityDbContext.Schema)));

        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<TokenProvider>();
        services.AddScoped<IUserDirectory, UserDirectory>();

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    NameClaimType = IdentityClaims.UserId,
                    RoleClaimType = IdentityClaims.Role

                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity");

        RegisterUser.MapEndpoint(group);
        LoginUser.MapEndpoint(group);
        GetCurrentUser.MapEndpoint(group);
        GrantRole.MapEndpoint(group);
        return app;
    }
    public static Task InitializeIdentityModuleAsync(this IServiceProvider services)
    {
        return IdentityInitializer.InitializeAsync(services);
    }
}