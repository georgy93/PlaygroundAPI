namespace Playground.Application.Features.Orders.GetAll;

using Common.Paging;
using Domain.Entities.Aggregates.OrderAggregate;
using InterpolatedSql.SqlBuilders;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using DapperQueryBuilder = InterpolatedSql.Dapper.SqlBuilders.QueryBuilder;

public sealed record GetOrdersQuery : IRequest<PagedResult<GetOrdersQueryResult>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;

    public string Search { get; init; }

    public string Status { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;

    internal sealed class GetOrdersQueryHandler(IConfiguration config) : IRequestHandler<GetOrdersQuery, PagedResult<GetOrdersQueryResult>>
    {
        private const int CommandTimeoutSeconds = 5;

        private readonly string _connectionString = config.GetConnectionString("DefaultConnection");

        public async Task<PagedResult<GetOrdersQueryResult>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
        {
            await using var connection = new SqlConnection(_connectionString);

            await connection.OpenAsync(cancellationToken);

            var countQuery = connection.QueryBuilder($"SELECT COUNT(*) FROM playground.Orders o /**where**/");
            AddFilters(countQuery, request);

            var totalCount = await countQuery.ExecuteScalarAsync<int>(commandTimeout: CommandTimeoutSeconds, cancellationToken: cancellationToken);

            var offset = (long)(request.PageNumber - 1) * request.PageSize;

            if (offset >= totalCount)
                return new PagedResult<GetOrdersQueryResult>([], request.PageNumber, request.PageSize, totalCount);

            var pageQuery = connection.QueryBuilder(
                $@"SELECT
                       o.{nameof(Order.Id):raw} AS {nameof(OrderRow.OrderNumber):raw},
                       o.{nameof(Order.OrderDate):raw} AS {nameof(OrderRow.Date):raw},
                       o.OrderStatusId AS {nameof(OrderRow.StatusId):raw},
                       o.{nameof(Order.BuyerEmail):raw} AS {nameof(OrderRow.BuyerEmail):raw},
                       o.ShippingCity AS {nameof(OrderRow.City):raw},
                       o.ShippingCountry AS {nameof(OrderRow.Country):raw},
                       ISNULL((SELECT SUM(oi.{nameof(OrderItem.Units):raw} * oi.{nameof(OrderItem.UnitPrice):raw})
                               FROM dbo.OrderItem oi
                               WHERE oi.OrderId = o.{nameof(Order.Id):raw}), 0) AS {nameof(OrderRow.Total):raw}
                   FROM playground.Orders o
                   /**where**/
                   ORDER BY o.{nameof(Order.OrderDate):raw} DESC, o.{nameof(Order.Id):raw} DESC
                   OFFSET {offset} ROWS FETCH NEXT {request.PageSize} ROWS ONLY");
            AddFilters(pageQuery, request);

            var rows = await pageQuery.QueryAsync<OrderRow>(commandTimeout: CommandTimeoutSeconds, cancellationToken: cancellationToken);

            var items = rows
                .Select(row => new GetOrdersQueryResult
                {
                    OrderNumber = row.OrderNumber,
                    Date = row.Date,
                    Status = OrderStatus.FromValue(row.StatusId).Name,
                    BuyerEmail = row.BuyerEmail,
                    City = row.City,
                    Country = row.Country,
                    Total = row.Total
                })
                .ToList();

            return new PagedResult<GetOrdersQueryResult>(items, request.PageNumber, request.PageSize, totalCount);
        }

        private static void AddFilters(DapperQueryBuilder query, GetOrdersQuery request)
        {
            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                var statusId = OrderStatus.FromName(request.Status, ignoreCase: true).Value;

                query.Where($"o.OrderStatusId = {statusId}");
            }

            var search = request.Search?.Trim();

            if (string.IsNullOrEmpty(search))
                return;

            var pattern = $"%{EscapeLikeWildcards(search)}%";

            List<FormattableString> matches =
            [
                $"o.BuyerEmail LIKE {pattern}",
                $"o.ShippingStreet LIKE {pattern}",
                $"o.ShippingCity LIKE {pattern}",
                $"o.ShippingCountry LIKE {pattern}",
                $"o.ShippingZipCode LIKE {pattern}",
                $"EXISTS (SELECT 1 FROM dbo.OrderItem oi WHERE oi.OrderId = o.Id AND oi.ProductName LIKE {pattern})"
            ];

            if (long.TryParse(search, out var orderNumber))
                matches.Add($"o.Id = {orderNumber}");

            query.Where(new Filters(Filters.FiltersType.OR, [.. matches]));
        }

        private static string EscapeLikeWildcards(string value) => value
            .Replace("[", "[[]")
            .Replace("%", "[%]")
            .Replace("_", "[_]");

        private sealed record OrderRow
        {
            public long OrderNumber { get; init; }

            public DateTime Date { get; init; }

            public int StatusId { get; init; }

            public string BuyerEmail { get; init; }

            public string City { get; init; }

            public string Country { get; init; }

            public decimal Total { get; init; }
        }
    }
}