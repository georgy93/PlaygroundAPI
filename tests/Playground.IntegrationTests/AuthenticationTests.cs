namespace Playground.IntegrationTests;

using API;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

public sealed class AuthenticationTests : IntegrationTest
{
    [Fact]
    public async Task Protected_Endpoint_Without_Token_Returns_Unauthorized()
    {
        // Act
        var response = await TestClient.GetAsync(ApiRoutes.Orders.Get.Replace("{orderId:int}", "1"), TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Protected_Endpoint_With_Invalid_Token_Returns_Unauthorized()
    {
        // Arrange
        TestClient.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-jwt");

        // Act
        var response = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_Revokes_The_Token()
    {
        // Arrange
        await AuthenticateAsync(TestCancellationToken);

        // Act
        var logoutResponse = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);
        var responseWithRevokedToken = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, responseWithRevokedToken.StatusCode);
    }
}
