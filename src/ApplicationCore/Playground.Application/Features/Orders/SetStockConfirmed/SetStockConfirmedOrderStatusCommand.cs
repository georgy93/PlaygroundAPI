namespace Playground.Application.Features.Orders.SetStockConfirmed;

public sealed record SetStockConfirmedOrderStatusCommand(long OrderNumber) : IRequest, ITransactionalCommand
{
    internal sealed class SetStockConfirmedOrderStatusCommandHandler : IRequestHandler<SetStockConfirmedOrderStatusCommand>
    {
        private readonly IOrderRepository _orderRepository;

        public SetStockConfirmedOrderStatusCommandHandler(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task Handle(SetStockConfirmedOrderStatusCommand request, CancellationToken cancellationToken)
        {
            var orderToUpdate = await _orderRepository.LoadAsync(request.OrderNumber, cancellationToken)
                ?? throw new RecordNotFoundException(request.OrderNumber);

            orderToUpdate.SetStockConfirmedStatus();

            await _orderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        }
    }
}