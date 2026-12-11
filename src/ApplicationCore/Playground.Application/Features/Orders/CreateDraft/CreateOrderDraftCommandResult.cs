namespace Playground.Application.Features.Orders.CreateDraft;

public sealed record CreateOrderDraftCommandResult
{
    public IEnumerable<OrderItemDto> OrderItems { get; init; } = [];

    public decimal Total { get; init; }

    public static CreateOrderDraftCommandResult FromOrder(Order order) => new()
    {
        OrderItems = order.OrderItems.Select(oi => new OrderItemDto
        {
            Discount = oi.Discount,
            ProductId = oi.ProductId,
            UnitPrice = oi.UnitPrice,
            PictureUrl = oi.PictureUri,
            Units = oi.Units,
            ProductName = oi.ProductName
        }),
        Total = order.GetTotal()
    };
}