namespace Playground.Application.Queries.GetOrderByIdQuery;

using Common.Exceptions;
using Domain.Entities.Aggregates.OrderAggregate;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public record GetOrderByIdQuery(int OrderId) : IRequest<GetOrderByIdQueryResult>
{
    public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, GetOrderByIdQueryResult>
    {
        private readonly string _connectionString;

        public GetOrderByIdQueryHandler(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
        }

        public async Task<GetOrderByIdQueryResult> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            using var connection = new SqlConnection(_connectionString);

            await connection.OpenAsync(cancellationToken);

            // https://github.com/Drizin/InterpolatedSql/tree/main/src/InterpolatedSql.Dapper
            var query = connection.SqlBuilder(
               @$"SELECT
                    o.{nameof(Order.Id):raw} as {nameof(GetOrderByIdQueryResult.OrderNumber):raw},
                    o.{nameof(Order.OrderDate):raw} as {nameof(GetOrderByIdQueryResult.Date):raw},
                    '' as {nameof(GetOrderByIdQueryResult.Description):raw},
                    o.ShippingCity as {nameof(GetOrderByIdQueryResult.City):raw},
                    o.ShippingCountry as {nameof(GetOrderByIdQueryResult.Country):raw},
                    o.ShippingStreet as {nameof(GetOrderByIdQueryResult.Street):raw},
                    o.ShippingZipCode as {nameof(GetOrderByIdQueryResult.ZipCode):raw},
                    o.OrderStatusId as StatusId,
                    oi.{nameof(OrderItem.ProductName):raw} as {nameof(OrderitemDto.ProductName):raw},
                    oi.{nameof(OrderItem.Units):raw} as {nameof(OrderitemDto.Units):raw},
                    oi.{nameof(OrderItem.UnitPrice):raw} as {nameof(OrderitemDto.UnitPrice):raw},
                    oi.{nameof(OrderItem.PictureUri):raw} as {nameof(OrderitemDto.PictureUrl):raw}
                FROM playground.Orders o
                LEFT JOIN dbo.OrderItem oi ON o.Id = oi.OrderId
                WHERE o.Id = {request.OrderId}");

            var result = await query.QueryAsync<dynamic>(commandTimeout: 5, cancellationToken: cancellationToken);

            if (!result.Any())
                throw new RecordNotFoundException(request.OrderId);

            return MapOrderItems(result);
        }

        private static GetOrderByIdQueryResult MapOrderItems(dynamic result)
        {
            var total = 0m;
            var orderItems = new List<OrderitemDto>();

            foreach (dynamic item in result)
            {
                var orderitem = new OrderitemDto
                {
                    ProductName = item.productname,
                    Units = item.units,
                    UnitPrice = (double)item.unitprice,
                    PictureUrl = item.pictureurl
                };

                total += item.units * item.unitprice;

                orderItems.Add(orderitem);
            }

            return new()
            {
                OrderNumber = result[0].ordernumber,
                Date = result[0].date,
                Status = OrderStatus.FromValue((int)result[0].statusid).Name,
                Description = result[0].description,
                Street = result[0].street,
                City = result[0].city,
                ZipCode = result[0].zipcode,
                Country = result[0].country,
                OrderItems = orderItems,
                Total = total
            };
        }
    }
}

public record OrderitemDto
{
    public string ProductName { get; init; }

    public int Units { get; init; }

    public double UnitPrice { get; init; }

    public string PictureUrl { get; init; }
}