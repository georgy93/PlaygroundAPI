namespace Playground.Application.Common.Caching;

internal static class OrderCacheKeys
{
    public const string Tag = "orders";

    public static string ById(long orderId) => $"order:{orderId}";
}
