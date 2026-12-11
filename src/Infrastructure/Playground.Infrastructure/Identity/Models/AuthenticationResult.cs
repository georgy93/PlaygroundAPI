namespace Playground.Infrastructure.Identity.Models;

public record AuthenticationSuccess(string Token, string RefreshToken);

public record AuthenticationFailure(params IReadOnlyCollection<string> Errors);

public readonly union AuthenticationResult(AuthenticationSuccess, AuthenticationFailure);