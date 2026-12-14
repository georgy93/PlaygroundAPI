namespace Playground.IntegrationTests.Configuration;

using API;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Persistence.EntityFramework;
using Persistence.EntityFramework.Extensions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

// The API on its own stores, shared by the tests of one collection. Collections run in parallel, the tests of a
// collection one at a time. Derive from it to change settings, replace services or seed data for a collection.
public class TestHost(ContainersFixture containers) : WebApplicationFactory<Startup>, IAsyncLifetime
{
    private TestStores _stores;

    public async ValueTask InitializeAsync()
    {
        _stores = await containers.ReserveStoresAsync(GetType().Name);

        // StartServer blocks while it migrates the database; Task.Run keeps that off xUnit's limited test threads.
        await Task.Run(StartServer);
    }

    // Runs before every test, so each one starts from the migrated schema plus the data SeedAsync adds.
    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        await _stores.ResetAsync(cancellationToken);

        await using var scope = Services.CreateAsyncScope();
        await SeedAsync(scope.ServiceProvider, cancellationToken);
    }

    protected virtual void ConfigureSettings(IDictionary<string, string> settings)
    {
    }

    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    protected virtual Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;

    protected override IHostBuilder CreateHostBuilder()
    {
        var settings = new Dictionary<string, string>(_stores.Settings);
        ConfigureSettings(settings);

        return Host
            .CreateDefaultBuilder()
            .ConfigureWebHostDefaults(builder => builder
                .UseStartup<Startup>()
                .UseTestServer()
                .ConfigureTestServices(ConfigureServices))
            .ConfigureAppConfiguration((hostingContext, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                config.AddInMemoryCollection(settings);
            });
    }

    // Program.Main migrates the real app, but the tests never run it; migrate before the background services start.
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = builder.Build();

        host.MigrateDataBaseAsync<AppDbContext>().GetAwaiter().GetResult();
        host.MigrateDataBaseAsync<IntegrationEventLogDbContext>().GetAwaiter().GetResult();

        host.Start();

        return host;
    }
}
