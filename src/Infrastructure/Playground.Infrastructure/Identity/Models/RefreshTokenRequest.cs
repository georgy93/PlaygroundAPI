namespace Playground.Infrastructure.Identity.Models;

using System.ComponentModel.DataAnnotations;

public record RefreshTokenRequest
{
    [Required]
    public string Token { get; init; }

    [Required]
    public string RefreshToken { get; init; }
}