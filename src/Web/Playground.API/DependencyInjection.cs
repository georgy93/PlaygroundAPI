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
                .AddControllers(opts =>
                {
                    opts.Filters.Add<AutoFluentValidationFilter>();
                })
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    //options.JsonSerializerOptions.Converters.Add(new JsonStringEnumMemberConverter());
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
            services.AddExceptionHandler<ModelValidationHandler>(); // ???

            // https://docs.fluentvalidation.net/en/latest/upgrading-to-11.html
            services
              .AddValidatorsFromAssemblyContaining(typeof(BaseValidator<>));

            ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;
            ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Stop;

            return services;
        }

        private IServiceCollection AddPresentationConfigurations(IConfiguration config) => services
            .Configure<ErrorHandlingSettings>(config.GetSection(nameof(ErrorHandlingSettings)))
            .Configure<ApiKeySettings>(config.GetSection(nameof(ApiKeySettings)));
    }
}