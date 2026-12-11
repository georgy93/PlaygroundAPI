namespace Playground.Infrastructure.Authorization;

using Microsoft.AspNetCore.Authorization;

internal sealed class WorksForCompanyRequirement : IAuthorizationRequirement
{
    public WorksForCompanyRequirement(string domainName)
    {
        DomainName = domainName;
    }

    public string DomainName { get; }
}