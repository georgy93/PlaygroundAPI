namespace Playground.API.Swagger.Examples;

using Infrastructure.Identity.Models;

public sealed class UserLoginRequestExample : IExamplesProvider<UserLoginRequest>
{
    public UserLoginRequest GetExamples() => new()
    {
        Email = UserRegistrationRequestExample.Email,
        Password = UserRegistrationRequestExample.Password
    };
}