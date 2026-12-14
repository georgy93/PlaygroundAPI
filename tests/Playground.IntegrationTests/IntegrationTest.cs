namespace Playground.IntegrationTests;

using API;
using Configuration;
using Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

public closed class IntegrationTest(TestHost host) : IAsyncLifetime
{
    private readonly TestHost _host = host;

    protected HttpClient TestClient { get; } = host.CreateClient();

    protected CancellationToken TestCancellationToken { get; } = TestContext.Current.CancellationToken;

    protected WebApplicationFactory<Startup> WebApplicationFactory => _host;

    public async ValueTask InitializeAsync() => await _host.ResetAsync(TestCancellationToken);

    public ValueTask DisposeAsync()
    {
        TestClient.Dispose();

        return ValueTask.CompletedTask;
    }

    protected async Task<AuthSuccessResponse> AuthenticateAsync(CancellationToken cancellationToken)
    {
        var tokens = await RegisterAsync(cancellationToken);

        UseAccessToken(tokens.Token);

        return tokens;
    }

    protected void UseAccessToken(string accessToken) => TestClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, accessToken);

    private async Task<AuthSuccessResponse> RegisterAsync(CancellationToken cancellationToken)
    {
        var response = await TestClient.PostAsJsonAsync(ApiRoutes.Identity.Register, new UserRegistrationRequest
        {
            Email = $"test{Guid.NewGuid():N}@integration.com",
            Password = "somePassword1234!"
        }, cancellationToken);

        return await response.Content.ReadAsAsync<AuthSuccessResponse>(cancellationToken);
    }
}