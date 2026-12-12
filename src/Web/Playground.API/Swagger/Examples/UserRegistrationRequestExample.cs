namespace Playground.API.Swagger.Examples;

using Infrastructure.Identity.Models;

public sealed class UserRegistrationRequestExample : IExamplesProvider<UserRegistrationRequest>
{
    internal const string Email = "john.smith@example.com";
    internal const string Password = "Passw0rd!2026";

    public UserRegistrationRequest GetExamples() => new()
    {
        Email = Email,
        Password = Password
    };
}