namespace Playground.UnitTests.Application;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Playground.Application.Common.Integration;
using Playground.Application.DomainEventHandlers;
using Playground.Application.IntegrationEvents.Events;
using Playground.Application.Services;
using Playground.Domain.SeedWork;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class SaveOrderStatusIntegrationEventDomainEventHandlerTests
{
    private const int OrderId = 42;
    private const long BuyerId = 5;
    private static readonly FullName BuyerName = new("Dwayne", "Rock", "Johnson");

    private readonly FakeTimeProvider _timeProvider = new();
    private readonly FakeBuyerRepository _buyers = new(BuyerId, new Buyer(new UserId(Guid.NewGuid()), Email.FromString("dwayne.johnson@example.com"), BuyerName));
    private readonly RecordingIntegrationEventService _integrationEvents = new();
    private readonly SaveOrderStatusIntegrationEventDomainEventHandler _handler;

    public SaveOrderStatusIntegrationEventDomainEventHandlerTests()
    {
        _handler = new SaveOrderStatusIntegrationEventDomainEventHandler(_buyers, _integrationEvents, NullLogger<SaveOrderStatusIntegrationEventDomainEventHandler>.Instance);
    }

    [Fact]
    public async Task Each_Status_Saves_Its_Own_Integration_Event_With_The_Buyer_Name()
    {
        using var cancellation = new CancellationTokenSource();
        var order = NewOrder();

        order.SetAwaitingValidationStatus();
        order.SetStockConfirmedStatus();
        order.SetPaidStatus();
        order.SetShippedStatus();
        await HandleAsync(order.DomainEvents, cancellation.Token);

        var saved = _integrationEvents.Saved.Cast<OrderStatusChangedBaseIntegrationEvent>().ToList();

        Assert.Equal(
            [
                (typeof(OrderStatusChangedToAwaitingValidationIntegrationEvent), OrderStatus.AwaitingValidation.Name),
                (typeof(OrderStatusChangedToStockConfirmedIntegrationEvent), OrderStatus.StockConfirmed.Name),
                (typeof(OrderStatusChangedToPaidIntegrationEvent), OrderStatus.Paid.Name),
                (typeof(OrderStatusChangedToShippedIntegrationEvent), OrderStatus.Shipped.Name)
            ],
            saved.Select(integrationEvent => (integrationEvent.GetType(), integrationEvent.OrderStatus)));

        Assert.All(saved, integrationEvent => Assert.Equal((OrderId, BuyerName.ToString()), (integrationEvent.OrderId, integrationEvent.BuyerName)));
        Assert.Equal([new OrderStockItem(7, 3)], Assert.IsType<OrderStatusChangedToAwaitingValidationIntegrationEvent>(saved[0]).OrderStockItems);
        Assert.Equal([new OrderStockItem(7, 3)], Assert.IsType<OrderStatusChangedToPaidIntegrationEvent>(saved[2]).OrderStockItems);
        Assert.All(_buyers.Tokens, token => Assert.Equal(cancellation.Token, token));
    }

    [Fact]
    public async Task Cancelling_Because_Stock_Was_Rejected_Saves_The_Cancelled_Integration_Event()
    {
        var order = NewOrder();

        order.SetAwaitingValidationStatus();
        order.SetCancelledStatusWhenStockIsRejected([7]);
        await HandleAsync(order.DomainEvents, TestContext.Current.CancellationToken);

        Assert.Collection(_integrationEvents.Saved,
            integrationEvent => Assert.IsType<OrderStatusChangedToAwaitingValidationIntegrationEvent>(integrationEvent),
            integrationEvent =>
            {
                var cancelled = Assert.IsType<OrderStatusChangedToCancelledIntegrationEvent>(integrationEvent);
                Assert.Equal((OrderId, OrderStatus.Cancelled.Name, BuyerName.ToString()), (cancelled.OrderId, cancelled.OrderStatus, cancelled.BuyerName));
            });
    }

    private Order NewOrder()
    {
        var address = new Address("lala st.", "NY", "NY", "USA", "232");
        var paymentMethod = new PaymentMethod(CardType.Visa, "dada", "23232", "212", "Hahao", DateTime.Now.AddYears(2), _timeProvider);
        var order = Order.New(_timeProvider, address, address, BuyerId, BuyerName, "username22", "dwayne.johnson@example.com", paymentMethod);

        order.AddOrderItem(productId: 7, "Book", unitPrice: 10, discount: 0, new Uri("https://example.com/book.png"), units: 3);
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, OrderId); // as if saved: the setter is protected

        return order;
    }

    private async Task HandleAsync(IEnumerable<MediatR.INotification> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            await (domainEvent switch
            {
                OrderStatusChangedToAwaitingValidationDomainEvent e => _handler.Handle(e, cancellationToken),
                OrderStatusChangedToStockConfirmedDomainEvent e => _handler.Handle(e, cancellationToken),
                OrderStatusChangedToPaidDomainEvent e => _handler.Handle(e, cancellationToken),
                OrderShippedDomainEvent e => _handler.Handle(e, cancellationToken),
                OrderCancelledDomainEvent e => _handler.Handle(e, cancellationToken),
                _ => Task.CompletedTask
            });
        }
    }

    private sealed class FakeBuyerRepository(long buyerId, Buyer buyer) : IBuyerRepository
    {
        public List<CancellationToken> Tokens { get; } = [];

        public IUnitOfWork UnitOfWork => throw new NotSupportedException();

        public Task<Buyer> LoadAsync(long id, CancellationToken cancellationToken)
        {
            Tokens.Add(cancellationToken);

            return Task.FromResult(id == buyerId ? buyer : null);
        }

        public ValueTask AddAsync(Buyer entity) => throw new NotSupportedException();

        public ValueTask<bool> ExistsAsync(long id, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class RecordingIntegrationEventService : IOrderingIntegrationEventService
    {
        public List<IntegrationEvent> Saved { get; } = [];

        public Task AddAndSaveEventAsync(IntegrationEvent evt)
        {
            Saved.Add(evt);

            return Task.CompletedTask;
        }

        public Task PublishEventsThroughEventBusAsync(Guid transactionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
