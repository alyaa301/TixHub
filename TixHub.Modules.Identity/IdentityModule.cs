using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace TixHub.Modules.Identity
{
    

    public static class IdentityModule
    {
        public static IServiceCollection AddIdentityModule(this IServiceCollection services)
        {
            return services;
        }

        public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/identity");

            group.MapGet("/ping", () => "Identity module is alive");

            return app;
        }
    }
}
