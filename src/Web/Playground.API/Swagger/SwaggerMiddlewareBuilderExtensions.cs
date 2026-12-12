namespace Playground.API.Swagger;

using Microsoft.OpenApi;

internal static class SwaggerMiddlewareBuilderExtensions
{
    public static IApplicationBuilder UseSwagger(this IApplicationBuilder app, IConfiguration configuration)
    {
        var swaggerSettings = configuration
            .GetSection(nameof(SwaggerSettings))
            .Get<SwaggerSettings>();

        return app
            .UseSwagger(opt =>
            {
                opt.RouteTemplate = swaggerSettings.JsonRoute;

                // 3.2 is the first version with a query operation; older versions hide it in an extension Swagger UI ignores.
                opt.OpenApiVersion = OpenApiSpecVersion.OpenApi3_2;
            })
            .UseSwaggerUI(opt =>
            {
                opt.SwaggerEndpoint(swaggerSettings.UIEndpoint, swaggerSettings.Description);
            });
    }
}