namespace Playground.Infrastructure.Identity.Models;

using System.ComponentModel.DataAnnotations;

public sealed record RefreshTokenRequest
{
    [Required]
    public string Token { get; init; }

    [Required]
    public string RefreshToken { get; init; }
}