namespace Playground.Infrastructure.Identity.Models;

public readonly union AuthenticationResult(AuthenticationSuccess, AuthenticationFailure);

public sealed record AuthenticationSuccess(string Token, string RefreshToken);

public sealed record AuthenticationFailure(params IReadOnlyCollection<string> Errors);