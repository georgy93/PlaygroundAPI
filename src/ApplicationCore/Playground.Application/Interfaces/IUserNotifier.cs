namespace Playground.Application.Interfaces;

public interface IUserNotifier
{
    Task NotifyAsync<T>(string userEmail, string type, T payload, CancellationToken cancellationToken);
}