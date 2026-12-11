namespace Playground.Infrastructure.DistributedLocking;

using Application.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Data;

/// <summary>
/// SQL Server application lock (sp_getapplock), the SQL Server equivalent of PostgreSQL's pg_try_advisory_xact_lock.
/// <para>
/// The lock is owned by a transaction on a dedicated connection, held open while the lock is held.
/// Rolling the transaction back releases it; if the process dies or the connection breaks, SQL Server rolls back and
/// releases it immediately, so a crashed holder never blocks the others. The (empty) transaction takes no other locks.
/// </para>
/// <para>Each held lock uses one pooled connection for its lifetime.</para>
/// </summary>
internal sealed class SqlServerDistributedLock(IConfiguration configuration, IOptions<DistributedLockSettings> options, ILogger<SqlServerDistributedLock> logger)
    : IDistributedLock
{
    private const int MaxResourceLength = 255; // sp_getapplock limit

    private readonly string _connectionString = configuration.GetConnectionString(options.Value.ConnectionStringName)
        ?? throw new InvalidOperationException($"Connection string '{options.Value.ConnectionStringName}' for the distributed lock is missing.");

    public async Task<IDistributedLockHandle> TryAcquireAsync(string name, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var resource = $"{settings.KeyPrefix}:{name}";

        if (resource.Length > MaxResourceLength)
            throw new ArgumentException($"Lock name '{resource}' is longer than {MaxResourceLength} characters.", nameof(name));

        var connection = new SqlConnection(_connectionString);
        SqlTransaction transaction = null;

        try
        {
            await connection.OpenAsync(cancellationToken);
            transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

            if (!await TryGetAppLockAsync(connection, transaction, resource, cancellationToken))
            {
                await ReleaseAsync(connection, transaction);

                return null;
            }

            return new DistributedLockHandle(
                name,
                keepAliveAsync: ct => IsLockHeldAsync(connection, transaction, resource, ct),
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

    private static async Task<bool> TryGetAppLockAsync(SqlConnection connection, SqlTransaction transaction, string resource, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("sp_getapplock", connection, transaction) { CommandType = CommandType.StoredProcedure };

        command.Parameters.Add(new SqlParameter("@Resource", SqlDbType.NVarChar, MaxResourceLength) { Value = resource });
        command.Parameters.Add(new SqlParameter("@LockMode", SqlDbType.VarChar, 32) { Value = "Exclusive" });
        command.Parameters.Add(new SqlParameter("@LockOwner", SqlDbType.VarChar, 32) { Value = "Transaction" });
        command.Parameters.Add(new SqlParameter("@LockTimeout", SqlDbType.Int) { Value = 0 }); // try once, don't wait

        var result = command.Parameters.Add(new SqlParameter("@Result", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue });

        await command.ExecuteNonQueryAsync(cancellationToken);

        // 0 = granted, 1 = granted after waiting, -1 = timed out (another holder), -2 = cancelled, -3 = deadlock victim, -999 = error
        return (int)result.Value >= 0;
    }

    private static async Task<bool> IsLockHeldAsync(SqlConnection connection, SqlTransaction transaction, string resource, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT APPLOCK_MODE('public', @Resource, 'Transaction');", connection, transaction);

        command.Parameters.Add(new SqlParameter("@Resource", SqlDbType.NVarChar, MaxResourceLength) { Value = resource });

        return await command.ExecuteScalarAsync(cancellationToken) is "Exclusive";
    }

    private static async ValueTask ReleaseAsync(SqlConnection connection, SqlTransaction transaction)
    {
        try
        {
            if (transaction?.Connection is not null)
                await transaction.RollbackAsync();
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();

            await connection.DisposeAsync();
        }
    }
}
