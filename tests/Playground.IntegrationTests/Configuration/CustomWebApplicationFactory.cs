namespace Playground.IntegrationTests.Configuration;

using API;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Infrastructure.Identity.Services;
using Persistence.EntityFramework;
using System.Collections.Generic;

public class CustomWebApplicationFactory : WebApplicationFactory<Startup>
{
    protected override IHostBuilder CreateHostBuilder() => Host
        .CreateDefaultBuilder()
        .ConfigureWebHostDefaults(builder => builder
            .UseStartup<Startup>()
            .UseTestServer()
            .ConfigureTestServices(services =>
            {
                // EF Core 9+ applies every IDbContextOptionsConfiguration, so the app's UseSqlServer must go too.
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();

                services.AddDbContext<AppDbContext>(options => options
                    .UseInMemoryDatabase("IntegrationTestsDb")
                    // The in-memory provider has no transactions; without this, BeginTransaction throws.
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

                services.RemoveAll<ITokenBlocklist>();
                services.AddSingleton<ITokenBlocklist, InMemoryTokenBlocklist>();
            }))
        .ConfigureAppConfiguration((hostingContext, config) =>
        {
            config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            config.AddInMemoryCollection(new Dictionary<string, string>
            {
                ["RateLimiting:Store"] = "InMemory",
                ["Notifications:Transport"] = "InMemory"
            });
        });
}
