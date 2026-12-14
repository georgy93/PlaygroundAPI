namespace Playground.Application.Features.Orders.SetPaid;

public sealed record SetPaidOrderStatusCommand(long OrderNumber) : IRequest, ITransactionalCommand
{
    internal sealed class SetPaidOrderStatusCommandHandler : IRequestHandler<SetPaidOrderStatusCommand>
    {
        private readonly IOrderRepository _orderRepository;

        public SetPaidOrderStatusCommandHandler(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task Handle(SetPaidOrderStatusCommand request, CancellationToken cancellationToken)
        {
            var orderToUpdate = await _orderRepository.LoadAsync(request.OrderNumber, cancellationToken) 
                ?? throw new RecordNotFoundException(request.OrderNumber);

            orderToUpdate.SetPaidStatus();

            await _orderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        }
    }
}