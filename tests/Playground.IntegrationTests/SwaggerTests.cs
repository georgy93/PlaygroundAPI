namespace Playground.IntegrationTests;

using API;
using API.Swagger.Examples;
using Application.Features.Orders.GetAll;
using Configuration;
using Infrastructure.Identity.Models;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

[Collection<SwaggerCollection>]
public class SwaggerTests(TestHost host) : IntegrationTest(host)
{
    [Fact]
    public async Task Swagger_Document_Describes_The_Orders_Query_Operation_With_Examples()
    {
        // Act
        var response = await TestClient.GetAsync("swagger/v1/swagger.json", TestCancellationToken);
        var json = await response.Content.ReadAsStringAsync(TestCancellationToken);
        using var document = JsonDocument.Parse(json);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var examples = document.RootElement
            .GetProperty("paths").GetProperty("/" + ApiRoutes.Orders.GetAll)
            .GetProperty("query").GetProperty("requestBody").GetProperty("content").GetProperty("application/json")
            .GetProperty("examples");
        Assert.Equal(new GetOrdersQueryExample().GetExamples().Select(e => e.Name), examples.EnumerateObject().Select(e => e.Name));
    }

    [Fact]
    public void Orders_Query_Examples_Pass_Validation()
    {
        var validator = new GetOrdersQueryValidator();

        Assert.All(new GetOrdersQueryExample().GetExamples(), example => Assert.True(validator.Validate(example.Value).IsValid, example.Name));
    }

    [Fact]
    public async Task Registration_And_Login_Examples_Register_And_Log_In_A_User()
    {
        // Act
        var registration = await TestClient.PostAsJsonAsync(ApiRoutes.Identity.Register, new UserRegistrationRequestExample().GetExamples(), TestCancellationToken);
        var login = await TestClient.PostAsJsonAsync(ApiRoutes.Identity.Login, new UserLoginRequestExample().GetExamples(), TestCancellationToken);
        var tokens = await login.Content.ReadAsAsync<AuthSuccessResponse>(TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.False(string.IsNullOrEmpty(tokens.Token));
    }
}
