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

public abstract class IntegrationTest : IDisposable
{
    protected IntegrationTest()
    {
        WebApplicationFactory = new CustomWebApplicationFactory();
        TestClient = WebApplicationFactory.CreateClient();
        TestCancellationToken = TestContext.Current.CancellationToken;
    }

    protected HttpClient TestClient { get; }

    protected CancellationToken TestCancellationToken { get; }

    protected WebApplicationFactory<Startup> WebApplicationFactory { get; }

    public virtual void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            WebApplicationFactory.Dispose();
            TestClient.Dispose();
        }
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

    ~IntegrationTest()
    {
        Dispose(false);
    }
}