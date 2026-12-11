namespace Playground.Application.Features.Orders.CreateDraft;

public class CreateOrderDraftCommand : IRequest<CreateOrderDraftCommandResult>
{
    public string BuyerId { get; init; }

    public IEnumerable<BasketItem> Items { get; init; } = [];

    internal sealed class CreateOrderDraftCommandHandler : IRequestHandler<CreateOrderDraftCommand, CreateOrderDraftCommandResult>
    {
        public Task<CreateOrderDraftCommandResult> Handle(CreateOrderDraftCommand request, CancellationToken cancellationToken)
        {
            var order = Order.NewDraft();
            var orderItems = request.Items.ToOrderItemsDTO();

            foreach (var item in orderItems)
            {
                order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, new Uri(item.PictureUrl), item.Units);
            }

            return Task.FromResult(CreateOrderDraftCommandResult.FromOrder(order));
        }
    }
}

public sealed record BasketItem
{
    public string Id { get; init; }

    public int ProductId { get; init; }

    public string ProductName { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal OldUnitPrice { get; init; }

    public int Quantity { get; init; }

    public string PictureUrl { get; init; }
}

internal static class BasketItemExtensions
{
    public static IEnumerable<OrderItemDto> ToOrderItemsDTO(this IEnumerable<BasketItem> basketItems) => basketItems.Select(item => item.ToOrderItemDTO());

    public static OrderItemDto ToOrderItemDTO(this BasketItem item) => new()
    {
        ProductId = item.ProductId,
        ProductName = item.ProductName,
        PictureUrl = item.PictureUrl,
        UnitPrice = item.UnitPrice,
        Units = item.Quantity
    };
}