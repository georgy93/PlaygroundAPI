namespace Playground.IntegrationTests;

using Application.Common.Integration;
using Application.IntegrationEvents.Events;
using Configuration;
using Domain.Entities.Aggregates.BuyerAggregate;
using Domain.Entities.Aggregates.OrderAggregate;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using Xunit;

[Collection<EmailsCollection>]
public class OrderStatusEmailTests(EmailsTestHost host) : IntegrationTest(host)
{
    private readonly RecordingEmailService _emails = host.Emails;

    [Fact]
    public async Task A_Buyer_With_Default_Settings_Gets_The_Email()
    {
        // Arrange
        var buyer = await AddBuyerAsync(NotificationSettings.Default);

        // Act
        await HandleAsync(NewEvent(buyer));

        // Assert
        Assert.Contains(_emails.Sent, email => email.To == buyer.Email);
    }

    [Fact]
    public async Task A_Buyer_Who_Turned_Order_Status_Emails_Off_Gets_None()
    {
        // Arrange
        var buyer = await AddBuyerAsync(new NotificationSettings(orderStatusEmails: false));

        // Act
        await HandleAsync(NewEvent(buyer));

        // Assert
        Assert.DoesNotContain(_emails.Sent, email => email.To == buyer.Email);
    }

    private async Task<Buyer> AddBuyerAsync(NotificationSettings settings)
    {
        var buyer = new Buyer(new UserId(Guid.NewGuid()), Email.FromString($"buyer{Guid.NewGuid():N}@integration.com"), new FullName("John", "Adam", "Smith"));
        buyer.ChangeNotificationSettings(settings);

        using var scope = WebApplicationFactory.Services.CreateScope();
        var buyers = scope.ServiceProvider.GetRequiredService<IBuyerRepository>();

        await buyers.AddAsync(buyer);
        await buyers.UnitOfWork.SaveEntitiesAsync(TestCancellationToken);

        return buyer;
    }

    // A fresh scope, so the handler reads the buyer back from the database.
    private async Task HandleAsync(OrderStatusChangedIntegrationEvent integrationEvent)
    {
        using var scope = WebApplicationFactory.Services.CreateScope();

        await scope.ServiceProvider
            .GetRequiredService<IIntegrationEventHandler<OrderStatusChangedIntegrationEvent>>()
            .Handle(integrationEvent, TestCancellationToken);
    }

    private static OrderStatusChangedIntegrationEvent NewEvent(Buyer buyer) =>
        new(OrderId: 1, buyer.Id, OrderStatus.Paid.Name, buyer.Email, DateTime.UtcNow, Total: 10m, Items: []);
}
