namespace Playground.Messaging.Kafka;

using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddKafkaMessaging(string bootstrapServers)
        {
            var healthCheckProducerConfiguration = new ProducerConfig
            {
                BootstrapServers = bootstrapServers,
                MessageSendMaxRetries = 0,
                MessageTimeoutMs = 1500,
                RequestTimeoutMs = 1500,
                SocketTimeoutMs = 1500,
            };

            services
                .AddHealthChecks()
                .AddKafka(healthCheckProducerConfiguration, timeout: TimeSpan.FromSeconds(3));

            return services;
        }
    }
}