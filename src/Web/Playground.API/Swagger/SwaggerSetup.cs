namespace Playground.API.Swagger;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;
using System.IO;
using System.Reflection;

internal static class SwaggerSetup
{
    public static IServiceCollection AddSwagger(this IServiceCollection services, IConfiguration configuration) => services
        .AddSwaggerGen(opt =>
        {
            var swaggerSettings = configuration
                .GetSection(nameof(SwaggerSettings))
                .Get<SwaggerSettings>();

            opt.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = swaggerSettings.Title,
                Description = swaggerSettings.Description,
                Version = swaggerSettings.Version
            });
            opt.ExampleFilters();
            opt.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
            {
                Description = "Paste the token from /api/v1/identity/login or /register (without the \"Bearer \" prefix)",
                BearerFormat = "JWT",
                Name = HeaderNames.Authorization,
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer"
            });
            opt.OperationFilter<BearerAuthOperationFilter>();
            opt.IncludeXmlComments(GetCommentsPath());

            /* <PropertyGroup>
                <GenerateDocumentationFile>true</GenerateDocumentationFile>
                <NoWarn>$(NoWarn);1591</NoWarn>
              </PropertyGroup>
            */
        })
        .AddSwaggerExamplesFromAssemblyOf<Startup>();


    private static string GetCommentsPath()
    {
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

        return xmlPath;
    }
}