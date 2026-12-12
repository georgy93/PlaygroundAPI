namespace Playground.API.Swagger.Examples;

using Application.Features.Orders.GetAll;
using Domain.Entities.Aggregates.OrderAggregate;
using System.Collections.Generic;

public sealed class GetOrdersQueryExample : IMultipleExamplesProvider<GetOrdersQuery>
{
    public IEnumerable<SwaggerExample<GetOrdersQuery>> GetExamples() =>
    [
        SwaggerExample.Create("All orders", "The first page of all orders, newest first",
            new GetOrdersQuery { PageNumber = 1, PageSize = GetOrdersQuery.DefaultPageSize }),

        SwaggerExample.Create("Search", "Orders whose number, buyer email, shipping address or a product name contains the text",
            new GetOrdersQuery { Search = "mug", PageNumber = 1, PageSize = 10 }),

        SwaggerExample.Create("By status", "Orders with the status, which is matched ignoring case",
            new GetOrdersQuery { Status = OrderStatus.AwaitingValidation.Name, PageNumber = 1, PageSize = 10 })
    ];
}
