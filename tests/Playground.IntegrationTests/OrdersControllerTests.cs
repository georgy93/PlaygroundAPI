namespace Playground.IntegrationTests;

using API;
using Application.Features.Orders.CreateDraft;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

public class OrdersControllerTests : IntegrationTest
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

    private static string OrderRoute(string route, int orderId) => route.Replace("{orderId:int}", orderId.ToString());
}
