namespace Playground.Infrastructure;

using Application.Common.Integration;
using Application.Interfaces;
using Application.Interfaces.Gateways;
using Authorization;
using Identity;
using Identity.Services;
using Messaging.Integration;
using Messaging.Rest.DelegatingHandlers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Playground.Application.Services;
using Playground.Domain.Services;
using Playground.Messaging.Kafka;
using Playground.Messaging.RabbitMq;
using Polly;
using Polly.Extensions.Http;
using Refit;
using Services;
using Services.Background;
using System.Text;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInfrastructure(IConfiguration configuration) => services
            .AddCaching()
            .AddCustomAuthentication(configuration)
            .AddCustomAuthorization()
            .AddServices()
            .AddBackgroundServices()
            .AddGateways()
            .AddKafkaMessaging()
            .AddRabbitMqMessaging(configuration)
            .AddIntegrationEventsMessaging();

        private IServiceCollection AddCaching()
        {
            // AddHybridCache also registers IMemoryCache for the local (L1) tier.
            // If an IDistributedCache (e.g. Redis) is registered, it is used automatically as the L2 tier.
            services.AddHybridCache(options =>
            {
                options.DefaultEntryOptions = new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(5),
                    LocalCacheExpiration = TimeSpan.FromMinutes(5)
                };
            });

            return services;
        }

        private IServiceCollection AddCustomAuthentication(IConfiguration configuration)
        {
            var jwtSettings = new JwtSettings();
            var jwtSettingsConfig = configuration.GetSection(nameof(JwtSettings));

            jwtSettingsConfig.Bind(jwtSettings);

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtSettings.Secret)),
                ValidateIssuer = false,
                ValidateAudience = false,
                RequireExpirationTime = false,
                ValidateLifetime = true
            };

            services.AddAuthentication(auth =>
            {
                auth.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                auth.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                auth.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(jwt =>
            {
                jwt.SaveToken = true;
                jwt.TokenValidationParameters = tokenValidationParameters;
            });

            return services
                .Configure<JwtSettings>(jwtSettingsConfig)
                .AddSingleton(tokenValidationParameters)
                .AddScoped<IIdentityService, IdentityService>();
        }

        private IServiceCollection AddCustomAuthorization() => services
            .AddSingleton<IAuthorizationHandler, WorksForCompanyHandler>()
            .AddAuthorizationCore(options =>
            {
                options.AddPolicy(AuthorizationPolicies.MustWorkForMe, policy =>
                {
                    policy.AddRequirements(new WorksForCompanyRequirement("me.com"));
                });
            });

        private IServiceCollection AddServices() => services
            .AddSingleton<IResponseCacheService, ResponseCacheInMemoryService>()
            .AddSingleton<IOrderingIntegrationEventService, OrderingIntegrationEventService>()
            .AddSingleton<TimeProvider>(TimeProvider.System)
            
            .AddScoped<ICurrentUserService, CurrentUserService>();

        private IServiceCollection AddBackgroundServices() => services
            .AddHostedService<KafkaConsumerBackgroundService>()
            .AddHostedService<KafkaProducerBackgroundService>()
            .AddHostedService<IntegrationEventsPublisherBackgroundService>();

        private IServiceCollection AddGateways()
        {
            services
                .AddRefitGeneratedClient<ISomeServiceGateway>(new RefitSettings())
                .ConfigureHttpClient(client =>
                {
                    client.BaseAddress = new Uri("https://www.githudb.com"); // error in link so that exception handlers are called
                    client.Timeout = TimeSpan.FromSeconds(3);
                })
                .AddHttpMessageHandler<RequestExceptionHandlingBehavior>()
                .AddHttpMessageHandler<RequestStatisticsBehavior>()
                .AddPolicyHandler(HttpPolicyExtensions
                    .HandleTransientHttpError()
                    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromMilliseconds(60)))
                .AddPolicyHandler(HttpPolicyExtensions
                    .HandleTransientHttpError()
                    .CircuitBreakerAsync(3, TimeSpan.FromSeconds(1))
                );

            return services
                .AddTransient<RequestExceptionHandlingBehavior>()
                .AddTransient<RequestStatisticsBehavior>();
        }

        private IServiceCollection AddIntegrationEventsMessaging() => services
            .AddScoped<IIntegrationEventsService, IntegrationEventsService>();
    }
}