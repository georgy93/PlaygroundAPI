namespace Playground.Application;

using Common;
using IntegrationEvents.EventHandlers;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApplication()
        {
            return services
                .AddMediatR(cfg =>
                {
                    cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly); // or cfg.RegisterServicesFromAssemblyContaining(typeof(DependencyInjection));
                    cfg.AddOpenBehavior(typeof(MetricsBehavior<,>));
                    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
                })
                .AddIntegrationEventHandler<OrderStatusChangedIntegrationEvent, OrderStatusChangedIntegrationEventHandler>();
        }
    }
}