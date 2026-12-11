namespace Playground.Infrastructure.Identity.Models;

public sealed record AuthenticationSuccess(string Token, string RefreshToken);

public sealed record AuthenticationFailure(params IReadOnlyCollection<string> Errors);

public readonly union AuthenticationResult(AuthenticationSuccess, AuthenticationFailure);