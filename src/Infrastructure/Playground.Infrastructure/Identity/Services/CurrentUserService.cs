namespace Playground.Infrastructure.Identity.Services;

using Domain.Services;
using Microsoft.AspNetCore.Http;

internal sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public string UserId => httpContextAccessor.HttpContext?.User?.FindFirst("id")?.Value ?? string.Empty;
}