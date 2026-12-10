namespace Playground.API.DTOs;

public record ErrorResponse
{
    public string ErrorCode { get; init; }

    public string Description { get; init; }
}