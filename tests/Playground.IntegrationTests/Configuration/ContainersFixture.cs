[assembly: Xunit.AssemblyFixture(typeof(Playground.IntegrationTests.Configuration.ContainersFixture))]

namespace Playground.IntegrationTests.Configuration;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Data.SqlClient;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Testcontainers.Kafka;
using Testcontainers.MsSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;
using Xunit;

public sealed class ContainersFixture : IAsyncLifetime
{
    private const string RabbitMqUser = "playground";
    private const string RabbitMqPassword = "playground";
    private const int RabbitMqPort = 5672;
    private const int RabbitMqManagementPort = 15672;
    private const int SmtpPort = 1025;
    private const int RedisDatabases = 16;

    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.2.0-management")
        .WithUsername(RabbitMqUser)
        .WithPassword(RabbitMqPassword)
        .WithPortBinding(RabbitMqManagementPort, true)
        .Build();
    private readonly KafkaContainer _kafka = new KafkaBuilder("apache/kafka:4.4.0").Build();
    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit")
        .WithPortBinding(SmtpPort, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(SmtpPort))
        .Build();

    private int _reservedStores;
    private ConnectionMultiplexer _redisAdmin;
    private HttpClient _rabbitMqManagement;

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_sqlServer.StartAsync(), _redis.StartAsync(), _rabbitMq.StartAsync(), _kafka.StartAsync(), _mailpit.StartAsync());

        _redisAdmin = await ConnectionMultiplexer.ConnectAsync($"{_redis.GetConnectionString()},allowAdmin=true");

        _rabbitMqManagement = new HttpClient
        {
            BaseAddress = new UriBuilder(Uri.UriSchemeHttp, _rabbitMq.Hostname, _rabbitMq.GetMappedPublicPort(RabbitMqManagementPort)).Uri
        };
        _rabbitMqManagement.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{RabbitMqUser}:{RabbitMqPassword}")));
    }

    public async Task<TestStores> ReserveStoresAsync(string hostName)
    {
        var index = Interlocked.Increment(ref _reservedStores) - 1;

        if (index >= RedisDatabases)
            throw new InvalidOperationException($"Redis has {RedisDatabases} databases, one per test host; start it with more to add test hosts.");

        var name = $"{hostName}_{index}";

        await PutRabbitMqAsync($"api/vhosts/{name}", "{}");
        await PutRabbitMqAsync($"api/permissions/{name}/{RabbitMqUser}", """{"configure":".*","write":".*","read":".*"}""");

        var sqlConnectionString = new SqlConnectionStringBuilder(_sqlServer.GetConnectionString())
        {
            InitialCatalog = $"Playground_{name}",
            MultipleActiveResultSets = true
        }.ConnectionString;

        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings:DefaultConnection"] = sqlConnectionString,
            ["ConnectionStrings:Redis"] = $"{_redis.GetConnectionString()},defaultDatabase={index}",
            ["ConnectionStrings:Kafka"] = _kafka.GetBootstrapAddress(),
            ["Kafka:ConsumerGroupId"] = $"PongConsumer-{name}",
            ["RabbitMqSettings:HostName"] = _rabbitMq.Hostname,
            ["RabbitMqSettings:Port"] = _rabbitMq.GetMappedPublicPort(RabbitMqPort).ToString(),
            ["RabbitMqSettings:VirtualHost"] = name,
            ["RabbitMqSettings:UserName"] = RabbitMqUser,
            ["RabbitMqSettings:Password"] = RabbitMqPassword,
            ["EmailSettings:SmtpHost"] = _mailpit.Hostname,
            ["EmailSettings:SmtpPort"] = _mailpit.GetMappedPublicPort(SmtpPort).ToString()
        };

        return new TestStores(settings, sqlConnectionString, _redisAdmin.GetServers().Single(), index, _rabbitMqManagement, name);
    }

    private async Task PutRabbitMqAsync(string uri, string json)
    {
        using var response = await _rabbitMqManagement.PutAsync(uri, new StringContent(json, Encoding.UTF8, "application/json"));

        response.EnsureSuccessStatusCode();
    }

    public async ValueTask DisposeAsync()
    {
        _rabbitMqManagement?.Dispose();
        _redisAdmin?.Dispose();

        await Task.WhenAll(
            _sqlServer.DisposeAsync().AsTask(),
            _redis.DisposeAsync().AsTask(),
            _rabbitMq.DisposeAsync().AsTask(),
            _kafka.DisposeAsync().AsTask(),
            _mailpit.DisposeAsync().AsTask());
    }
}
