namespace Playground.Application.Features.Orders.Create;

using Interfaces;

public record CreateOrderCommand : IRequest<long>, ITransactionalCommand
{
    public long UserId { get; init; }

    public string UserName { get; init; }

    public string FirstName { get; init; }

    public string Surname { get; init; }

    public string LastName { get; init; }

    public string Email { get; init; }

    public AddressDto ShippingAddress { get; init; }

    public AddressDto BillingAddress { get; init; }

    public string CardNumber { get; init; }

    public string CardHolderName { get; init; }

    public DateTime CardExpiration { get; init; }

    public string CardSecurityNumber { get; init; }

    public int CardTypeId { get; init; }

    public IEnumerable<OrderItemDto> OrderItems { get; init; } = [];

    internal sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, long>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IOrderingIntegrationEventService _orderingIntegrationEventService;
        private readonly IIdGenerator _idGenerator;
        private readonly ILogger<CreateOrderCommandHandler> _logger;
        private readonly TimeProvider _timeProvider;

        // Using DI to inject infrastructure persistence Repositories
        public CreateOrderCommandHandler(IOrderingIntegrationEventService orderingIntegrationEventService,
                                         IOrderRepository orderRepository,
                                         IIdGenerator idGenerator,
                                         ILogger<CreateOrderCommandHandler> logger,
                                         TimeProvider timeProvider)
        {
            _orderRepository = orderRepository;
            _orderingIntegrationEventService = orderingIntegrationEventService;
            _idGenerator = idGenerator;
            _logger = logger;
            _timeProvider = timeProvider;
        }

        public async Task<long> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
        {
            var shippingAddress = new Address(request.ShippingAddress.Street, request.ShippingAddress.City, request.ShippingAddress.State, request.ShippingAddress.Country, request.ShippingAddress.ZipCode);
            var billingAddress = new Address(request.BillingAddress.Street, request.BillingAddress.City, request.BillingAddress.State, request.BillingAddress.Country, request.BillingAddress.ZipCode);
            var cardType = CardType.FromValue(request.CardTypeId);
            var paymentMethod = new PaymentMethod(cardType, "", request.CardNumber, request.CardSecurityNumber, request.CardHolderName, request.CardExpiration, _timeProvider);
            var fullName = new FullName(request.FirstName, request.Surname, request.LastName);

            await _orderingIntegrationEventService.AddAndSaveEventAsync(new OrderStartedIntegrationEvent(request.UserId));

            var order = Order.New(_idGenerator.NewId(), _timeProvider, shippingAddress, billingAddress, request.UserId, fullName, request.UserName, request.Email, paymentMethod);

            foreach (var item in request.OrderItems)
            {
                order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, new Uri(item.PictureUrl), item.Units);
            }

            _logger.LogCreatingOrder(order);

            await _orderRepository.AddAsync(order);
            await _orderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            return order.Id;
        }
    }
}