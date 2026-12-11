namespace Playground.Infrastructure.Identity.Models;

public sealed record AuthSuccessResponse(string Token, string RefreshToken);