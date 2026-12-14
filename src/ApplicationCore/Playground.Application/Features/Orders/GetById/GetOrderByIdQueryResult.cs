namespace Playground.Application.Features.Orders.GetById;

public sealed record GetOrderByIdQueryResult
{
    public long OrderNumber { get; init; }

    public DateTime Date { get; init; }

    public string Status { get; init; }

    public string Description { get; init; }

    public string Street { get; init; }

    public string City { get; init; }

    public string ZipCode { get; init; }

    public string Country { get; init; }

    public IEnumerable<OrderitemDto> OrderItems { get; init; } = [];

    public decimal Total { get; init; }
}

public sealed record OrderitemDto
{
    public string ProductName { get; init; }

    public int Units { get; init; }

    public double UnitPrice { get; init; }

    public string PictureUrl { get; init; }
}
