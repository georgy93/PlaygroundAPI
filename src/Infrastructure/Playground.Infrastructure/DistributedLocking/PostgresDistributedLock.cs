namespace Playground.Infrastructure.DistributedLocking;

using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// PostgreSQL advisory lock (pg_try_advisory_xact_lock), the same approach as SqlServerDistributedLock.
/// <para>
/// The lock is owned by a transaction on a dedicated connection, held open while the lock is held.
/// Rolling the transaction back releases it; if the process dies or the connection breaks, PostgreSQL ends the
/// transaction and releases it immediately. The (empty) transaction takes no other locks.
/// </para>
/// <para>Each held lock uses one pooled connection for its lifetime.</para>
/// </summary>
internal sealed class PostgresDistributedLock(IConfiguration configuration, IOptions<DistributedLockSettings> options, ILogger<PostgresDistributedLock> logger)
    : IDistributedLock
{
    private readonly string _connectionString = configuration.GetConnectionString(options.Value.ConnectionStringName)
        ?? throw new InvalidOperationException($"Connection string '{options.Value.ConnectionStringName}' for the distributed lock is missing.");

    public async Task<IDistributedLockHandle> TryAcquireAsync(string name, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var key = ToAdvisoryLockKey($"{settings.KeyPrefix}:{name}");

        var connection = new NpgsqlConnection(_connectionString);
        NpgsqlTransaction transaction = null;

        try
        {
            await connection.OpenAsync(cancellationToken);
            transaction = await connection.BeginTransactionAsync(cancellationToken);

            await using var command = new NpgsqlCommand("SELECT pg_try_advisory_xact_lock(@key);", connection, transaction);
            command.Parameters.AddWithValue("key", key);

            // Returns immediately: true if acquired, false if another session holds it.
            if (await command.ExecuteScalarAsync(cancellationToken) is not true)
            {
                await ReleaseAsync(connection, transaction);

                return null;
            }

            return new DistributedLockHandle(
                name,
                keepAliveAsync: ct => IsLockHeldAsync(connection, transaction, key, ct),
                settings.KeepAliveInterval,
                releaseAsync: () => ReleaseAsync(connection, transaction),
                logger);
        }
        catch
        {
            await ReleaseAsync(connection, transaction);
            throw;
        }
    }

    // Advisory locks are keyed by a bigint. The key is derived from the name with SHA-256 rather than PostgreSQL's
    // hashtext(): that is an internal, undocumented function returning only 32 bits (more collisions between names).
    // Big-endian read: the same key on every machine.
    private static long ToAdvisoryLockKey(string resource)
        => BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(resource)));

    // Verifies on the holder's own connection that the lock is still there: fails if the connection broke (lock released by the server).
    // In pg_locks a bigint advisory key is split into classid (high 32 bits) and objid (low 32 bits), with objsubid = 1.
    private static async Task<bool> IsLockHeldAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, long key, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT 1
                FROM pg_locks
                WHERE locktype = 'advisory'
                  AND pid = pg_backend_pid()
                  AND granted
                  AND classid::bigint = @classId
                  AND objid::bigint = @objId
                  AND objsubid = 1);
            """, connection, transaction);

        command.Parameters.AddWithValue("classId", (long)((ulong)key >> 32));
        command.Parameters.AddWithValue("objId", (long)((ulong)key & 0xFFFFFFFF));

        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    private static async ValueTask ReleaseAsync(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        try
        {
            // Connection is null once the transaction has completed: nothing to roll back then.
            if (transaction?.Connection is not null)
                await transaction.RollbackAsync();
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();

            // Back to the pool with the transaction ended, so no lock goes with it (a broken connection is discarded by the pool).
            await connection.DisposeAsync();
        }
    }
}
