namespace Playground.Application.DomainEventHandlers;

internal sealed class UpdateOrderWhenBuyerAndPaymentMethodVerifiedDomainEventHandler : INotificationHandler<BuyerAndPaymentMethodVerifiedDomainEvent>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<UpdateOrderWhenBuyerAndPaymentMethodVerifiedDomainEventHandler> _logger;

    public UpdateOrderWhenBuyerAndPaymentMethodVerifiedDomainEventHandler(IOrderRepository orderRepository, ILogger<UpdateOrderWhenBuyerAndPaymentMethodVerifiedDomainEventHandler> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task Handle(BuyerAndPaymentMethodVerifiedDomainEvent buyerPaymentMethodVerifiedEvent, CancellationToken cancellationToken)
    {
        var orderToUpdate = await _orderRepository.LoadAsync(buyerPaymentMethodVerifiedEvent.OrderId, CancellationToken.None);

        orderToUpdate.SetBuyerAndPaymentMethod(buyerPaymentMethodVerifiedEvent.Buyer.Id, buyerPaymentMethodVerifiedEvent.Payment.Id);

        _logger.LogOrderPaymentMethodUpdated(buyerPaymentMethodVerifiedEvent.OrderId, buyerPaymentMethodVerifiedEvent.Payment.Id);
    }
}