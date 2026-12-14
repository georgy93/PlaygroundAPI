namespace Playground.IntegrationTests;

using API;
using Configuration;
using Infrastructure.Identity;
using Infrastructure.Identity.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

[Collection<IdentityCollection>]
public sealed class AuthenticationTests(TestHost host) : IntegrationTest(host)
{
    [Fact]
    public async Task Protected_Endpoint_Without_Token_Returns_Unauthorized()
    {
        // Act
        var response = await TestClient.GetAsync(ApiRoutes.Orders.Get.Replace("{orderId:long}", "1"), TestCancellationToken);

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

    [Fact]
    public async Task Refresh_Issues_New_Tokens_And_Revokes_The_Old_Access_Token()
    {
        // Arrange
        var tokens = await AuthenticateAsync(TestCancellationToken);

        // Act
        var refreshResponse = await RefreshAsync(tokens);
        var refreshedTokens = await refreshResponse.Content.ReadAsAsync<AuthSuccessResponse>(TestCancellationToken);
        var responseWithOldAccessToken = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);
        UseAccessToken(refreshedTokens.Token);
        var responseWithNewAccessToken = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        Assert.NotEqual(tokens.Token, refreshedTokens.Token);
        Assert.NotEqual(tokens.RefreshToken, refreshedTokens.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, responseWithOldAccessToken.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, responseWithNewAccessToken.StatusCode);
    }

    [Fact]
    public async Task Reusing_A_Rotated_Refresh_Token_Revokes_The_Users_Tokens()
    {
        // Arrange
        var tokens = await AuthenticateAsync(TestCancellationToken);
        var refreshedTokens = await (await RefreshAsync(tokens)).Content.ReadAsAsync<AuthSuccessResponse>(TestCancellationToken);

        // Act
        var reuseResponse = await RefreshAsync(tokens);
        var refreshAfterReuseResponse = await RefreshAsync(refreshedTokens);
        UseAccessToken(refreshedTokens.Token);
        var responseWithRefreshedAccessToken = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);

        // Assert
        await AssertRefreshFailedAsync(reuseResponse, IdentityErrors.RefreshedTokenIsAlreadyUsed);
        await AssertRefreshFailedAsync(refreshAfterReuseResponse, IdentityErrors.RefreshTokenIsInvalidated);
        Assert.Equal(HttpStatusCode.Unauthorized, responseWithRefreshedAccessToken.StatusCode);
    }

    [Fact]
    public async Task Logout_Revokes_The_Refresh_Token()
    {
        // Arrange
        var tokens = await AuthenticateAsync(TestCancellationToken);

        // Act
        await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);
        var refreshResponse = await RefreshAsync(tokens);

        // Assert
        await AssertRefreshFailedAsync(refreshResponse, IdentityErrors.RefreshTokenIsInvalidated);
    }

    [Fact]
    public async Task Logout_All_Revokes_Every_Session_Of_The_User()
    {
        // Arrange
        var credentials = new UserRegistrationRequest { Email = $"test{Guid.NewGuid():N}@integration.com", Password = "somePassword1234!" };
        var firstSession = await ReadTokensAsync(await TestClient.PostAsJsonAsync(ApiRoutes.Identity.Register, credentials, TestCancellationToken));
        var secondSession = await ReadTokensAsync(await TestClient.PostAsJsonAsync(
            ApiRoutes.Identity.Login,
            new UserLoginRequest { Email = credentials.Email, Password = credentials.Password },
            TestCancellationToken));
        var otherUsersSession = await AuthenticateAsync(TestCancellationToken);

        // Act
        UseAccessToken(firstSession.Token);
        var logoutAllResponse = await TestClient.PostAsync(ApiRoutes.Identity.LogoutAll, null, TestCancellationToken);
        var responseWithFirstAccessToken = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);
        UseAccessToken(secondSession.Token);
        var responseWithSecondAccessToken = await TestClient.PostAsync(ApiRoutes.Identity.Logout, null, TestCancellationToken);
        var refreshFirstSessionResponse = await RefreshAsync(firstSession);
        var refreshSecondSessionResponse = await RefreshAsync(secondSession);
        var refreshOtherUsersSessionResponse = await RefreshAsync(otherUsersSession);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, logoutAllResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, responseWithFirstAccessToken.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, responseWithSecondAccessToken.StatusCode);
        await AssertRefreshFailedAsync(refreshFirstSessionResponse, IdentityErrors.RefreshTokenIsInvalidated);
        await AssertRefreshFailedAsync(refreshSecondSessionResponse, IdentityErrors.RefreshTokenIsInvalidated);
        Assert.Equal(HttpStatusCode.OK, refreshOtherUsersSessionResponse.StatusCode);
    }

    [Fact]
    public async Task Refresh_With_Unknown_Refresh_Token_Fails()
    {
        // Arrange
        var tokens = await AuthenticateAsync(TestCancellationToken);

        // Act
        var refreshResponse = await RefreshAsync(tokens with { RefreshToken = "unknown" });

        // Assert
        await AssertRefreshFailedAsync(refreshResponse, IdentityErrors.TokenDoesNotExist);
    }

    private Task<HttpResponseMessage> RefreshAsync(AuthSuccessResponse tokens) => TestClient.PostAsJsonAsync(
        ApiRoutes.Identity.Refresh,
        new RefreshTokenRequest { Token = tokens.Token, RefreshToken = tokens.RefreshToken },
        TestCancellationToken);

    private Task<AuthSuccessResponse> ReadTokensAsync(HttpResponseMessage response) => response.Content
        .ReadAsAsync<AuthSuccessResponse>(TestCancellationToken);

    private async Task AssertRefreshFailedAsync(HttpResponseMessage response, string expectedError)
    {
        var failure = await response.Content.ReadAsAsync<AuthFailedResponse>(TestCancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedError, failure.Errors);
    }
}
