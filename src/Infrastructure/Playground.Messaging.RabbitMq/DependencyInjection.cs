namespace Playground.Messaging.RabbitMq;

using Abstract;
using Concrete;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddRabbitMqMessaging(IConfiguration configuration)
        {
            services
                .AddHealthChecks()
                .AddRabbitMQ(async sp =>
                {
                    var connection = sp.GetRequiredService<IRabbitMQPersistentConnection>();
                                        
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));

                    if (!await connection.TryConnectAsync(timeout.Token))
                        throw new InvalidOperationException("RabbitMQ is not connected.");

                    return connection.Connection;

                }, name: "RabbitMQ", timeout: TimeSpan.FromSeconds(3));

            return services
                .Configure<RabbitMqSettings>(configuration.GetSection(nameof(RabbitMqSettings)))
                .AddSingleton<IRabbitMQPersistentConnection, DefaultRabbitMQPersistentConnection>(sp =>
                {
                    var rabbitMqSettings = sp.GetRequiredService<IOptions<RabbitMqSettings>>().Value;
                    var logger = sp.GetRequiredService<ILogger<DefaultRabbitMQPersistentConnection>>();

                    return new DefaultRabbitMQPersistentConnection(rabbitMqSettings.ToConnectionFactory(), rabbitMqSettings.ConnectFailureCooldown, logger);
                })
                .AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>()
                .AddSingleton<IRabbitMqConsumer, RabbitMqConsumer>();
        }
    }
}
