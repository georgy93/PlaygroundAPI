namespace Playground.Application.Common;

/// <summary>
/// Marks a MediatR command that changes data. Its handler runs inside one database transaction (TransactionBehavior):
/// the business changes and the integration events raised while handling it (written to the outbox) are committed together,
/// and those events are published to the message broker right after the commit.
/// <para>Queries and commands that don't touch the database don't need it.</para>
/// </summary>
public interface ITransactionalCommand
{
}
