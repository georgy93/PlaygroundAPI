namespace Playground.UnitTests.Application;

using Microsoft.Extensions.Logging.Abstractions;
using Playground.Application.IntegrationEvents.EventHandlers;
using Playground.Application.IntegrationEvents.Events;
using Playground.Application.Interfaces;
using Playground.Domain.SeedWork;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class OrderStatusChangedIntegrationEventHandlerTests
{
    private const long BuyerId = 7;
    private const string BuyerEmail = "dwayne.johnson@example.com";

    private readonly FakeBuyerRepository _buyers = new();
    private readonly RecordingEmailService _emails = new();
    private readonly OrderStatusChangedIntegrationEventHandler _handler;

    public OrderStatusChangedIntegrationEventHandlerTests()
    {
        _handler = new OrderStatusChangedIntegrationEventHandler(_buyers, _emails, NullLogger<OrderStatusChangedIntegrationEventHandler>.Instance);
    }

    [Fact]
    public async Task A_Buyer_With_Default_Settings_Gets_The_Email()
    {
        _buyers.Add(BuyerId, NewBuyer());

        await _handler.Handle(NewEvent(), TestContext.Current.CancellationToken);

        Assert.Equal(BuyerEmail, Assert.Single(_emails.Sent).To);
    }

    [Fact]
    public async Task A_Buyer_Who_Turned_Order_Status_Emails_Off_Gets_None()
    {
        var buyer = NewBuyer();
        buyer.ChangeNotificationSettings(new NotificationSettings(orderStatusEmails: false));
        _buyers.Add(BuyerId, buyer);

        await _handler.Handle(NewEvent(), TestContext.Current.CancellationToken);

        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task An_Order_Without_A_Buyer_Record_Still_Gets_The_Email()
    {
        await _handler.Handle(NewEvent(), TestContext.Current.CancellationToken);

        Assert.Equal(BuyerEmail, Assert.Single(_emails.Sent).To);
    }

    private static Buyer NewBuyer() => new(new UserId(Guid.NewGuid()), Email.FromString(BuyerEmail), new FullName("Dwayne", "Rock", "Johnson"));

    private static OrderStatusChangedIntegrationEvent NewEvent() =>
        new(OrderId: 42, BuyerId, OrderStatus.Paid.Name, BuyerEmail, new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc), Total: 10m, Items: []);

    private sealed class FakeBuyerRepository : IBuyerRepository
    {
        private readonly Dictionary<long, Buyer> _buyers = [];

        public IUnitOfWork UnitOfWork => throw new NotSupportedException();

        public void Add(long id, Buyer buyer) => _buyers[id] = buyer;

        public Task<Buyer> LoadAsync(long id, CancellationToken cancellationToken) => Task.FromResult(_buyers.GetValueOrDefault(id));

        public ValueTask AddAsync(Buyer entity) => throw new NotSupportedException();

        public ValueTask<bool> ExistsAsync(long id, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class RecordingEmailService : IEmailService
    {
        public List<EmailMessage> Sent { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(message);

            return Task.CompletedTask;
        }
    }
}
