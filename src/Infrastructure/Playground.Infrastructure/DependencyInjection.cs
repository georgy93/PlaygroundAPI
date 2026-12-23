namespace Playground.Infrastructure;

using Application.Common.Integration;
using Application.Interfaces;
using Application.Interfaces.Gateways;
using Authorization;
using DistributedLocking;
using Email;
using Identity;
using Identity.Services;
using IdGeneration;
using Messaging.Integration;
using Messaging.Rest.DelegatingHandlers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Notifications;
using Observability;
using Playground.Domain.Services;
using Playground.Messaging.Kafka;
using Playground.Messaging.RabbitMq;
using Polly;
using Polly.Extensions.Http;
using RateLimiting;
using Refit;
using Services;
using Services.Background;
using StackExchange.Redis;
using System.Net;
using System.Net.Mail;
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
            .AddDistributedLocking(configuration)
            .AddCustomAuthentication(configuration)
            .AddCustomAuthorization()
            .AddCustomRateLimiting(configuration)
            .AddServices()
            .AddIdGeneration(configuration)
            .AddEmail(configuration)
            .AddMetrics(configuration)
            .AddBackgroundServices()
            .AddGateways()
            .AddKafkaMessaging(configuration.GetConnectionString("Kafka"))
            .AddRabbitMqMessaging(configuration)
            .AddIntegrationEventsMessaging()
            .AddNotifications(configuration);

        private IServiceCollection AddCaching(IConfiguration configuration)
        {
            var redisConnectionString = configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Redis connection string is missing.");
                        
            services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                var redis = ConnectionMultiplexer.Connect(redisConnectionString);

                if (sp.GetService<RedisCommandMetrics>() is { } metrics)
                    redis.RegisterProfiler(metrics.GetSession);

                return redis;
            });

            services
                .AddHealthChecks()
                .AddRedis(sp => sp.GetRequiredService<IConnectionMultiplexer>(), name: "Redis", timeout: TimeSpan.FromSeconds(3));

            static Task<IConnectionMultiplexer> GetMultiplexer(IServiceProvider sp) => Task.FromResult(sp.GetRequiredService<IConnectionMultiplexer>());

            services
                .AddFusionCache()
                .WithOptions(options =>
                {
                    options.DistributedCacheCircuitBreakerDuration = TimeSpan.FromSeconds(10);
                    options.BackplaneCircuitBreakerDuration = TimeSpan.FromSeconds(10);
                    options.EnableSyncEventHandlersExecution = true; // CacheMetrics needs the events in order
                })
                .WithDefaultEntryOptions(options =>
                {
                    options.Duration = TimeSpan.FromMinutes(5);
                })
                .WithSerializer(new FusionCacheSystemTextJsonSerializer())
                .WithDistributedCache(sp => new RedisCache(new RedisCacheOptions { ConnectionMultiplexerFactory = () => GetMultiplexer(sp) }))
                .WithBackplane(sp => new RedisBackplane(new RedisBackplaneOptions { ConnectionMultiplexerFactory = () => GetMultiplexer(sp) }))
                .WithPostSetup((sp, cache) => sp.GetService<CacheMetrics>()?.Observe(cache))
                .AsHybridCache();

            return services;
        }

        private IServiceCollection AddDistributedLocking(IConfiguration configuration)
        {
            var section = configuration.GetSection(DistributedLockSettings.SectionName);
            var provider = section.Get<DistributedLockSettings>()?.Provider ?? DistributedLockProvider.SqlServer;

            services
                .AddOptions<DistributedLockSettings>()
                .Bind(section)
                .Validate(settings => settings.KeepAliveInterval > TimeSpan.Zero && settings.KeepAliveInterval < settings.LeaseDuration,
                          $"{DistributedLockSettings.SectionName}:{nameof(DistributedLockSettings.KeepAliveInterval)} must be positive and shorter than {nameof(DistributedLockSettings.LeaseDuration)}.")
                .ValidateOnStart();

            return provider switch
            {
                DistributedLockProvider.SqlServer => services.AddSingleton<IDistributedLock, SqlServerDistributedLock>(),
                DistributedLockProvider.Redis => services.AddSingleton<IDistributedLock, RedisDistributedLock>(),
                DistributedLockProvider.Postgres => services.AddSingleton<IDistributedLock, PostgresDistributedLock>(),
                _ => throw new InvalidOperationException($"Unknown distributed lock provider '{provider}'.")
            };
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
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                RequireExpirationTime = true,
                ValidateLifetime = true,
                ClockSkew = jwtSettings.ClockSkew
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
                jwt.EventsType = typeof(BlocklistJwtBearerEvents);
            });

            return services
                .Configure<JwtSettings>(jwtSettingsConfig)
                .AddSingleton(tokenValidationParameters)
                .AddSingleton<ITokenBlocklist, RedisTokenBlocklist>()
                .AddScoped<BlocklistJwtBearerEvents>()
                .AddScoped<IIdentityService, IdentityService>();
        }

        private IServiceCollection AddCustomAuthorization() => services
            .AddSingleton<IAuthorizationHandler, WorksForCompanyHandler>()
            .AddAuthorizationCore(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .Build();

                options.AddPolicy(AuthorizationPolicies.MustWorkForMe, policy =>
                {
                    policy.AddRequirements(new WorksForCompanyRequirement("me.com"));
                });
            });

        private IServiceCollection AddServices() => services
            .AddSingleton<IResponseCacheService, ResponseCacheInMemoryService>()
            .AddSingleton<TimeProvider>(TimeProvider.System)
            
            .AddScoped<ICurrentUserService, CurrentUserService>();

        private IServiceCollection AddIdGeneration(IConfiguration configuration)
        {
            var datacenterId = configuration.GetValue<int>("IdGenerator:DatacenterId");
            var machineId = configuration.GetValue<int>("IdGenerator:MachineId");

            return services.AddSingleton<IIdGenerator>(sp => new SnowflakeIdGenerator(datacenterId, machineId, sp.GetRequiredService<TimeProvider>()));
        }

        private IServiceCollection AddBackgroundServices() => services
            .AddHostedService<KafkaConsumerBackgroundService>()
            .AddHostedService<KafkaProducerBackgroundService>()
            .AddHostedService<IntegrationEventsPublisherBackgroundService>()
            .AddHostedService<IntegrationEventsConsumerBackgroundService>()
            .AddHostedService<RefreshTokenCleanupBackgroundService>();

        private IServiceCollection AddEmail(IConfiguration configuration)
        {
            var settings = configuration.GetSection(nameof(EmailSettings)).Get<EmailSettings>() ?? new EmailSettings();

            services
                .AddFluentEmail(settings.FromAddress, settings.FromName)
                .AddSmtpSender(() => new SmtpClient(settings.SmtpHost, settings.SmtpPort)
                {
                    EnableSsl = settings.EnableSsl,
                    Credentials = string.IsNullOrEmpty(settings.UserName) ? null : new NetworkCredential(settings.UserName, settings.Password)
                });

            return services.AddScoped<IEmailService, FluentEmailService>();
        }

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