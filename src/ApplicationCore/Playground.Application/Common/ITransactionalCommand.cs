namespace Playground.Application.Common;

/// <summary>The handler runs in one database transaction (TransactionBehavior); outbox events are published after the commit.</summary>
public interface ITransactionalCommand
{
}
