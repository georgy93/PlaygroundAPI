namespace Playground.Application.Common.Caching;

public static class OrderCacheKeys
{
    public const string Tag = "orders";

    public static string ById(int orderId) => $"order:{orderId}";
}
