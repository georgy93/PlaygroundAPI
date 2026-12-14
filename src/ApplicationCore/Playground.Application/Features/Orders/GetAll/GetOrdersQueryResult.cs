namespace Playground.Application.Features.Orders.GetAll;

public sealed record GetOrdersQueryResult
{
    public long OrderNumber { get; init; }

    public DateTime Date { get; init; }

    public string Status { get; init; }

    public string BuyerEmail { get; init; }

    public string City { get; init; }

    public string Country { get; init; }

    public decimal Total { get; init; }
}