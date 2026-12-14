namespace Playground.UnitTests.Application;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Playground.Application.Common.Caching;
using Playground.Application.DomainEventHandlers;
using Playground.Application.Interfaces;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class OrderChangedDomainEventHandlerTests
{
    private const string BuyerEmail = "dwayne.johnson@example.com";

    private readonly FakeTimeProvider _timeProvider = new();
    private readonly List<string> _calls = [];

    [Fact]
    public async Task The_Order_Leaves_The_Cache_Before_The_Buyer_Is_Notified()
    {
        var order = NewOrder();
        var handler = NewHandler(new RecordingCache(_calls));

        await handler.Handle(new OrderChangedDomainEvent(order), TestContext.Current.CancellationToken);

        Assert.Equal([$"evict {OrderCacheKeys.ById(order.Id)}", $"notify {BuyerEmail}"], _calls);
    }

    [Fact]
    public async Task The_Buyer_Is_Notified_Even_When_The_Cache_Fails()
    {
        var handler = NewHandler(new RecordingCache(_calls, failWith: new InvalidOperationException("Redis is down")));

        await handler.Handle(new OrderChangedDomainEvent(NewOrder()), TestContext.Current.CancellationToken);

        Assert.Equal([$"notify {BuyerEmail}"], _calls);
    }

    private OrderChangedDomainEventHandler NewHandler(HybridCache cache)
        => new(cache, new RecordingNotifier(_calls), _timeProvider, NullLogger<OrderChangedDomainEventHandler>.Instance);

    private Order NewOrder()
    {
        var address = new Address("lala st.", "NY", "NY", "USA", "232");
        var paymentMethod = new PaymentMethod(CardType.Visa, "dada", "23232", "212", "Hahao", _timeProvider.GetUtcNow().UtcDateTime.AddYears(2), _timeProvider);

        return Order.New(new SnowflakeId(42), _timeProvider, address, address, 1, new FullName("Dwayne", "Rock", "Johnson"), "username22", BuyerEmail, paymentMethod);
    }

    private sealed class RecordingCache(List<string> calls, Exception failWith = null) : HybridCache
    {
        public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            if (failWith is not null)
                throw failWith;

            calls.Add($"evict {key}");

            return ValueTask.CompletedTask;
        }

        public override ValueTask<T> GetOrCreateAsync<TState, T>(string key, TState state, Func<TState, CancellationToken, ValueTask<T>> factory,
            HybridCacheEntryOptions options = null, IEnumerable<string> tags = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public override ValueTask SetAsync<T>(string key, T value, HybridCacheEntryOptions options = null, IEnumerable<string> tags = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingNotifier(List<string> calls) : IUserNotifier
    {
        public Task NotifyAsync<T>(string userEmail, string type, T payload, CancellationToken cancellationToken)
        {
            calls.Add($"notify {userEmail}");

            return Task.CompletedTask;
        }
    }
}
