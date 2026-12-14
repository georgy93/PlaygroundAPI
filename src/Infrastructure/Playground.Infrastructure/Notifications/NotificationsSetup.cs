namespace Playground.Infrastructure.Notifications;

using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

internal static class NotificationsSetup
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddNotifications(IConfiguration configuration)
        {
            var section = configuration.GetSection(NotificationsSettings.SectionName);
            var transport = section.Get<NotificationsSettings>()?.Transport ?? NotificationsTransport.Redis;

            services
                .Configure<NotificationsSettings>(section)
                .AddSingleton<NotificationStreams>();

            return transport switch
            {
                NotificationsTransport.Redis => services
                    .AddSingleton<IUserNotifier, RedisUserNotifier>()
                    .AddHostedService<RedisNotificationSubscriber>(),
                NotificationsTransport.InMemory => services.AddSingleton<IUserNotifier, InMemoryUserNotifier>(),
                _ => throw new InvalidOperationException($"Unknown notifications transport '{transport}'.")
            };
        }
    }
}
