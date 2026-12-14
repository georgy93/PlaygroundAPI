namespace Playground.IntegrationTests.Configuration;

using Microsoft.Data.SqlClient;
using Respawn;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

// One test host's share of the containers: its own database, Redis database and RabbitMQ virtual host.
public sealed class TestStores(
    IReadOnlyDictionary<string, string> settings,
    string sqlConnectionString,
    IServer redis,
    int redisDatabase,
    HttpClient rabbitMqManagement,
    string virtualHost)
{
    private Respawner _respawner;

    public IReadOnlyDictionary<string, string> Settings => settings;

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        var queues = await rabbitMqManagement.GetFromJsonAsync<RabbitMqQueue[]>($"api/queues/{virtualHost}?columns=name", cancellationToken);

        foreach (var queue in queues)
        {
            using var response = await rabbitMqManagement.DeleteAsync($"api/queues/{virtualHost}/{Uri.EscapeDataString(queue.Name)}/contents", cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        await using (var connection = new SqlConnection(sqlConnectionString))
        {
            await connection.OpenAsync(cancellationToken);

            // Created on first use, once the host has migrated the database.
            _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions { TablesToIgnore = ["__EFMigrationsHistory"] });

            await _respawner.ResetAsync(connection);
        }

        await redis.FlushDatabaseAsync(redisDatabase);
    }

    private sealed record RabbitMqQueue(string Name);
}
