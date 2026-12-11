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
using Persistence.EntityFramework;

public class CustomWebApplicationFactory : WebApplicationFactory<Startup>
{
    protected override IHostBuilder CreateHostBuilder() => Host
        .CreateDefaultBuilder()
        .ConfigureWebHostDefaults(builder => builder
            .UseStartup<Startup>()
            .UseTestServer()
            // ConfigureTestServices runs AFTER Startup.ConfigureServices, so the registrations below replace the app's.
            .ConfigureTestServices(services =>
            {
                // AddDbContext (EF Core 9+) registers the provider setup as IDbContextOptionsConfiguration<TContext>, and every
                // registration is applied. Removing only AppDbContext would leave UseSqlServer in place next to
                // UseInMemoryDatabase ("Services for database providers ... have been registered").
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();

                services.AddDbContext<AppDbContext>(options => options
                    .UseInMemoryDatabase("IntegrationTestsDb")
                    // The in-memory provider has no transactions; without this, BeginTransaction throws.
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            }))
        .ConfigureAppConfiguration((hostingContext, config) =>
        {
            config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        });
}
