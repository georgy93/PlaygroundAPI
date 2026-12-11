namespace Playground.API;

using Behavior.Filters;
using Behavior.Middlewares;
using Behavior.Settings;
using FluentValidation;
using FluentValidations;
using System.Text.Json.Serialization;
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

            // All error responses are RFC 7807 ProblemDetails, with a traceId to correlate with the logs:
            // exceptions (GlobalExceptionHandler), [ApiController] model-binding errors and bare status codes (UseStatusCodePages).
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
                         //.AllowCredentials(); // causes exception
                         );
                 });
        }

        private IServiceCollection AddFluentValidations()
        {
            // Validators run in the MediatR pipeline (ValidationBehavior), for every command/query whatever sent it
            // (controller, message consumer, background job). A failure throws ValidationException -> 400 in GlobalExceptionHandler.
            // https://docs.fluentvalidation.net/en/latest/upgrading-to-11.html
            services
              .AddValidatorsFromAssemblyContaining(typeof(BaseValidator<>));

            // Stop at the first failing rule of a property (no "required" + "too short" for the same empty field),
            // but keep validating the other properties, so the client gets all errors in one response.
            ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;

            return services;
        }

        private IServiceCollection AddPresentationConfigurations(IConfiguration config) => services
            .Configure<ApiKeySettings>(config.GetSection(nameof(ApiKeySettings)));
    }
}