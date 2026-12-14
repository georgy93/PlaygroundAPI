namespace Playground.IntegrationTests;

using API;
using Application.Features.Orders.CreateDraft;
using Application.Features.Orders.GetAll;
using Configuration;
using Infrastructure.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;
using JsonContent = System.Net.Http.Json.JsonContent;

[Collection<OrdersCollection>]
public class OrdersControllerTests(TestHost host) : IntegrationTest(host)
{
    [Fact]
    public async Task Create_Draft_Returns_The_Priced_Items()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);
        var command = new CreateOrderDraftCommand
        {
            Items =
            [
                new BasketItem { ProductId = 1, ProductName = "Mug", UnitPrice = 10.5m, Quantity = 2, PictureUrl = "https://example.com/mug.png" },
                new BasketItem { ProductId = 2, ProductName = "Pen", UnitPrice = 4m, Quantity = 1, PictureUrl = "https://example.com/pen.png" }
            ]
        };

        // Act
        var response = await TestClient.PostAsJsonAsync(ApiRoutes.Orders.CreateDraft, command, TestCancellationToken);
        var draft = await response.Content.ReadAsAsync<CreateOrderDraftCommandResult>(TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(25m, draft.Total);
        Assert.Equal(2, draft.OrderItems.Count());
    }

    [Fact]
    public async Task Create_Draft_Without_Items_Returns_BadRequest()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await TestClient.PostAsJsonAsync(ApiRoutes.Orders.CreateDraft, new CreateOrderDraftCommand(), TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(ApiRoutes.Orders.SetAwaitingValidation)]
    [InlineData(ApiRoutes.Orders.SetStockConfirmed)]
    [InlineData(ApiRoutes.Orders.SetPaid)]
    [InlineData(ApiRoutes.Orders.Ship)]
    [InlineData(ApiRoutes.Orders.Cancel)]
    public async Task Changing_The_Status_Of_An_Unknown_Order_Returns_NotFound(string route)
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await TestClient.PostAsync(OrderRoute(route, 987654), null, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Changing_The_Status_With_An_Invalid_Order_Id_Returns_BadRequest()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await TestClient.PostAsync(OrderRoute(ApiRoutes.Orders.Ship, 0), null, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rejecting_Stock_Without_Product_Ids_Returns_BadRequest()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await TestClient.PostAsJsonAsync(OrderRoute(ApiRoutes.Orders.SetStockRejected, 1), Array.Empty<int>(), TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0, 20, null)]
    [InlineData(1, 0, null)]
    [InlineData(1, 101, null)]
    [InlineData(1, 20, "Unknown")]
    public async Task Querying_Orders_With_Invalid_Paging_Or_Status_Returns_BadRequest(int pageNumber, int pageSize, string status)
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await QueryOrdersAsync(new GetOrdersQuery { PageNumber = pageNumber, PageSize = pageSize, Status = status });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Querying_Orders_With_A_Too_Long_Search_Returns_BadRequest()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await QueryOrdersAsync(new GetOrdersQuery { Search = new string('a', 101) });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Getting_Orders_Is_Not_Allowed()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var response = await TestClient.GetAsync(ApiRoutes.Orders.GetAll, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task Reading_Orders_Returns_The_Rate_Limit_Headers()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);
        var ordersRead = GetLimit("OrdersRead");
        var global = GetLimit("GlobalPerIp");

        // Act
        var first = await QueryOrdersAsync(InvalidQuery);
        var second = await QueryOrdersAsync(InvalidQuery);

        // Assert
        Assert.Equal($"\"{OrdersReadPolicy}\";q={ordersRead.PermitLimit};w={ordersRead.WindowSeconds}", GetPolicyField(first, RateLimitHeaders.Policy, OrdersReadPolicy));
        Assert.Equal($"\"{GlobalPolicy}\";q={global.PermitLimit};w={global.WindowSeconds}", GetPolicyField(first, RateLimitHeaders.Policy, GlobalPolicy));
        Assert.Equal(ordersRead.PermitLimit - 1, ParseRateLimit(first, OrdersReadPolicy).Available);
        Assert.Equal(ordersRead.PermitLimit - 2, ParseRateLimit(second, OrdersReadPolicy).Available);
        // Registering the user was the address's first request.
        Assert.Equal(global.PermitLimit - 3, ParseRateLimit(second, GlobalPolicy).Available);
        Assert.InRange(ParseRateLimit(second, OrdersReadPolicy).WindowSeconds, 1, ordersRead.WindowSeconds);
    }

    [Fact]
    public async Task Reading_Orders_Too_Often_Returns_TooManyRequests_For_That_User_Only()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);
        var ordersRead = GetLimit("OrdersRead");

        for (var i = 0; i < ordersRead.PermitLimit; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await QueryOrdersAsync(InvalidQuery)).StatusCode);

        // Act
        var rejected = await QueryOrdersAsync(InvalidQuery);
        var rejectedGet = await TestClient.GetAsync(OrderRoute(ApiRoutes.Orders.Get, 1), TestCancellationToken);
        await AuthenticateAsync(TestCancellationToken);
        var otherUser = await QueryOrdersAsync(InvalidQuery);

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal(0, ParseRateLimit(rejected, OrdersReadPolicy).Available);
        var retryAfterSeconds = (long)rejected.Headers.RetryAfter.Delta.Value.TotalSeconds;
        Assert.InRange(ParseRateLimit(rejected, OrdersReadPolicy).WindowSeconds, retryAfterSeconds - 1, retryAfterSeconds);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedGet.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, otherUser.StatusCode);
    }

    [Fact]
    public async Task Calling_Any_Endpoint_Too_Often_From_One_Address_Returns_TooManyRequests_For_That_Address_Only()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);
        var global = GetLimit("GlobalPerIp");

        // Registering the user was the address's first request.
        for (var i = 1; i < global.PermitLimit; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await ShipInvalidOrderAsync(TestClient)).StatusCode);

        // Act
        var rejected = await ShipInvalidOrderAsync(TestClient);
        using var otherAddressClient = CreateClientFrom(IPAddress.Parse("203.0.113.7"));
        var otherAddress = await ShipInvalidOrderAsync(otherAddressClient);

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal(0, ParseRateLimit(rejected, GlobalPolicy).Available);
        var retryAfterSeconds = (long)rejected.Headers.RetryAfter.Delta.Value.TotalSeconds;
        Assert.InRange(ParseRateLimit(rejected, GlobalPolicy).WindowSeconds, retryAfterSeconds - 1, retryAfterSeconds);
        Assert.Equal(HttpStatusCode.BadRequest, otherAddress.StatusCode);
        Assert.Equal(global.PermitLimit - 1, ParseRateLimit(otherAddress, GlobalPolicy).Available);
    }

    [Fact]
    public async Task Unauthenticated_Requests_Count_Against_The_Address()
    {
        // Arrange
        var global = GetLimit("GlobalPerIp");

        for (var i = 0; i < global.PermitLimit; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await TestClient.GetAsync(OrderRoute(ApiRoutes.Orders.Get, 1), TestCancellationToken)).StatusCode);

        // Act
        var rejected = await TestClient.GetAsync(OrderRoute(ApiRoutes.Orders.Get, 1), TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    private const string OrdersReadPolicy = "orders-read";
    private const string GlobalPolicy = "global";

    // Invalid on purpose: validation answers it before the database, which these tests don't have.
    private static GetOrdersQuery InvalidQuery => new() { PageSize = 0 };

    private (int PermitLimit, long WindowSeconds) GetLimit(string name)
    {
        var section = WebApplicationFactory.Services.GetRequiredService<IConfiguration>().GetSection($"RateLimiting:{name}");

        return (section.GetValue<int>("PermitLimit"), (long)section.GetValue<TimeSpan>("Window").TotalSeconds);
    }

    private static string GetPolicyField(HttpResponseMessage response, string header, string policy) =>
        Assert.Single(response.Headers.GetValues(header), value => value.StartsWith($"\"{policy}\";", StringComparison.Ordinal));

    private static (long Available, long WindowSeconds) ParseRateLimit(HttpResponseMessage response, string policy)
    {
        var match = Regex.Match(GetPolicyField(response, RateLimitHeaders.RateLimit, policy), $"^\"{policy}\";a=(\\d+);w=(\\d+)$");
        Assert.True(match.Success);

        return (long.Parse(match.Groups[1].Value), long.Parse(match.Groups[2].Value));
    }

    private Task<HttpResponseMessage> ShipInvalidOrderAsync(HttpClient client) =>
        client.PostAsync(OrderRoute(ApiRoutes.Orders.Ship, 0), null, TestCancellationToken);

    private HttpClient CreateClientFrom(IPAddress address)
    {
        var server = WebApplicationFactory.Server;
        var client = new HttpClient(server.CreateHandler(context => context.Connection.RemoteIpAddress = address)) { BaseAddress = server.BaseAddress };
        client.DefaultRequestHeaders.Authorization = TestClient.DefaultRequestHeaders.Authorization;

        return client;
    }

    private async Task<HttpResponseMessage> QueryOrdersAsync(GetOrdersQuery query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Query, ApiRoutes.Orders.GetAll) { Content = JsonContent.Create(query) };

        return await TestClient.SendAsync(request, TestCancellationToken);
    }

    private static string OrderRoute(string route, long orderId) => route.Replace("{orderId:long}", orderId.ToString());
}
