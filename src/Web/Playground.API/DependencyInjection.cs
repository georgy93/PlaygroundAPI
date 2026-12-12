namespace Playground.API;

using Behavior.Middlewares;
using Behavior.Settings;
using FluentValidation;
using Infrastructure.RateLimiting;
using Microsoft.Net.Http.Headers;
using Playground.Application.Common;
using Swagger;
using System.Text.Json;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPresentation(IConfiguration config) => services
            .AddPresentationConfigurations(config)
            .AddCustomWebApi()
            .AddHttpContextAccessor()
            .AddFluentValidations()
            .AddSwagger(config);

        private IServiceCollection AddCustomWebApi()
        {
            services
                .AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    //options.JsonSerializerOptions.Converters.Add(new JsonStringEnumMemberConverter());
                });

            services.AddProblemDetails(options =>
            {
                options.CustomizeProblemDetails = context =>
                {
                    var environment = context.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>();
                    // Only for real server errors: for 4xx the title/detail/errors already say what is wrong.
                    if (environment.IsDevelopment() && context.Exception is not null && context.ProblemDetails.Status >= StatusCodes.Status500InternalServerError)
                        context.ProblemDetails.Extensions["exception"] = context.Exception.ToString();
                };
            });

            services.AddExceptionHandler<GlobalExceptionHandler>();

            return services
                 .AddCors(options =>
                 {
                     options.AddPolicy("AllowAll",
                         builder => builder
                             .AllowAnyOrigin()
                             .AllowAnyMethod()
                             .AllowAnyHeader()
                             .WithExposedHeaders(RateLimitHeaders.Policy, RateLimitHeaders.RateLimit, HeaderNames.RetryAfter)
                         //.AllowCredentials(); // causes exception
                         );
                 });
        }

        private IServiceCollection AddFluentValidations()
        {
            // https://docs.fluentvalidation.net/en/latest/upgrading-to-11.html
            services
              .AddValidatorsFromAssemblyContaining(typeof(BaseValidator<>));

            // One error per property, but every property is validated.
            ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;

            return services;
        }

        private IServiceCollection AddPresentationConfigurations(IConfiguration config) => services
            .Configure<ApiKeySettings>(config.GetSection(nameof(ApiKeySettings)));
    }
}