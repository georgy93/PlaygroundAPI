namespace Playground.Application.Queries.GetOrderByIdQuery;

using Common.Caching;
using Common.Exceptions;
using Domain.Entities.Aggregates.OrderAggregate;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;

public record GetOrderByIdQuery(int OrderId) : IRequest<GetOrderByIdQueryResult>
{
    public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, GetOrderByIdQueryResult>
    {
        private static readonly HybridCacheEntryOptions CacheOptions = new()
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromMinutes(5)
        };

        private readonly string _connectionString;
        private readonly HybridCache _cache;

        public GetOrderByIdQueryHandler(IConfiguration config, HybridCache cache)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
            _cache = cache;
        }

        public async Task<GetOrderByIdQueryResult> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken) =>
            await _cache.GetOrCreateAsync(
                OrderCacheKeys.ById(request.OrderId),
                (Handler: this, request.OrderId),
                static (state, ct) => new ValueTask<GetOrderByIdQueryResult>(state.Handler.LoadOrderAsync(state.OrderId, ct)),
                CacheOptions,
                tags: [OrderCacheKeys.Tag],
                cancellationToken: cancellationToken);

        private async Task<GetOrderByIdQueryResult> LoadOrderAsync(int orderId, CancellationToken cancellationToken)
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
                WHERE o.Id = {orderId}");

            var result = await query.QueryAsync<dynamic>(commandTimeout: 5, cancellationToken: cancellationToken);

            if (!result.Any())
                throw new RecordNotFoundException(orderId);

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