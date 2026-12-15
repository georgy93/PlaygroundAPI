namespace Playground.Application.Common.Logging;

internal static partial class ApplicationLog
{
    [LoggerMessage(LogLevel.Information, "----- Creating Order - Order: {@Order}")]
    public static partial void LogCreatingOrder(this ILogger logger, Order order);

    [LoggerMessage(LogLevel.Trace, "Order with Id: {OrderId} has been successfully updated to status {Status}.")]
    public static partial void LogOrderStatusUpdated(this ILogger logger, long orderId, string status);

    [LoggerMessage(LogLevel.Information, "Order with Id: {OrderId} has been successfully updated with payment method {PaymentMethodId}.")]
    public static partial void LogOrderPaymentMethodUpdated(this ILogger logger, long orderId, int paymentMethodId);

    [LoggerMessage(LogLevel.Debug, "Evicted order {OrderId} from cache.")]
    public static partial void LogOrderEvictedFromCache(this ILogger logger, long orderId);

    [LoggerMessage(LogLevel.Warning, "Could not evict order {OrderId} from cache; notifying the buyer anyway.")]
    public static partial void LogOrderCacheEvictionFailed(this ILogger logger, Exception exception, long orderId);

    [LoggerMessage(LogLevel.Warning, "Order {OrderId} has no buyer email; no status email sent.")]
    public static partial void LogOrderStatusEmailSkipped(this ILogger logger, long orderId);

    [LoggerMessage(LogLevel.Information, "Sent the {OrderStatus} email for order {OrderId}.")]
    public static partial void LogOrderStatusEmailSent(this ILogger logger, string orderStatus, long orderId);

    [LoggerMessage(LogLevel.Information, "The buyer of order {OrderId} turned order status emails off; no status email sent.")]
    public static partial void LogOrderStatusEmailTurnedOff(this ILogger logger, long orderId);
}
