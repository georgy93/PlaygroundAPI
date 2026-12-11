namespace Playground.Messaging.RabbitMq;

internal static class Extensions
{
    extension(RabbitMqSettings rabbitMqSettings)
    {
        public IConnectionFactory ToConnectionFactory(string connectionNameSuffix = null) => new ConnectionFactory
        {
            HostName = rabbitMqSettings.HostName,
            Port = rabbitMqSettings.Port,
            VirtualHost = rabbitMqSettings.VirtualHost,
            UserName = rabbitMqSettings.UserName,
            Password = rabbitMqSettings.Password,
            ClientProvidedName = rabbitMqSettings.ClientProvidedConnectionName + connectionNameSuffix,
            RequestedConnectionTimeout = rabbitMqSettings.ConnectionTimeout,

            // Once connected, the client re-establishes a lost connection by itself and restores its channels,
            // exchanges, queues and consumers. Application code must NOT open a second connection meanwhile.
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            RequestedHeartbeat = TimeSpan.FromSeconds(30)
        };
    }
}
