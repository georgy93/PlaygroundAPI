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
using Microsoft.Extensions.Caching.StackExchangeRedis;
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
using StackExchange.Redis;
using System.Text;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInfrastructure(IConfiguration configuration) => services
            .AddCaching(configuration)
            .AddCustomAuthentication(configuration)
            .AddCustomAuthorization()
            .AddServices()
            .AddBackgroundServices()
            .AddGateways()
            .AddKafkaMessaging()
            .AddRabbitMqMessaging(configuration)
            .AddIntegrationEventsMessaging();

        private IServiceCollection AddCaching(IConfiguration configuration)
        {
            var redisConnectionString = configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Redis connection string is missing.");
                        
            // With abortConnect=false in the connection string, startup doesn't fail if Redis is down: it reconnects in the background.
            services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));

            Task<IConnectionMultiplexer> GetMultiplexer(IServiceProvider sp) => Task.FromResult(sp.GetRequiredService<IConnectionMultiplexer>());

            services
                .AddFusionCache()
                .WithOptions(options =>
                {
                    // If Redis is down, skip it for a while instead of paying the timeout on every request.
                    options.DistributedCacheCircuitBreakerDuration = TimeSpan.FromSeconds(10);
                    options.BackplaneCircuitBreakerDuration = TimeSpan.FromSeconds(10);
                })
                .WithDefaultEntryOptions(options =>
                {
                    options.Duration = TimeSpan.FromMinutes(5);
                })
                .WithSerializer(new FusionCacheSystemTextJsonSerializer())
                .WithDistributedCache(sp => new RedisCache(new RedisCacheOptions { ConnectionMultiplexerFactory = () => GetMultiplexer(sp) }))
                .WithBackplane(sp => new RedisBackplane(new RedisBackplaneOptions { ConnectionMultiplexerFactory = () => GetMultiplexer(sp) }))
                .AsHybridCache();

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