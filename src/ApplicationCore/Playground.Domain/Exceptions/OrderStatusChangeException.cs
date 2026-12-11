namespace Playground.Domain.Exceptions;

using Microsoft.AspNetCore.Http;

public sealed class OrderStatusChangeException(OrderStatus currentStatus, OrderStatus newStatus)
    : BusinessException($"Is not possible to change the order status from {currentStatus} to {newStatus}.")
{
    public override int HttpStatusCode => StatusCodes.Status409Conflict;
}
