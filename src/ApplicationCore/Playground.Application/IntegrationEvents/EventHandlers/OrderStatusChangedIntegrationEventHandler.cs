namespace Playground.Application.IntegrationEvents.EventHandlers;

using Interfaces;
using System.Globalization;
using System.Net;
using System.Text;

internal sealed class OrderStatusChangedIntegrationEventHandler(
    IBuyerRepository buyerRepository,
    IEmailService emailService,
    ILogger<OrderStatusChangedIntegrationEventHandler> logger)
    : IIntegrationEventHandler<OrderStatusChangedIntegrationEvent>
{
    public async Task Handle(OrderStatusChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(integrationEvent.BuyerEmail))
        {
            logger.LogOrderStatusEmailSkipped(integrationEvent.OrderId);
            return;
        }

        var buyer = await buyerRepository.LoadAsync(integrationEvent.BuyerId, cancellationToken);

        // An order can exist before its buyer record does; such a buyer gets the default settings.
        if (!(buyer?.NotificationSettings ?? NotificationSettings.Default).OrderStatusEmails)
        {
            logger.LogOrderStatusEmailTurnedOff(integrationEvent.OrderId);
            return;
        }

        await emailService.SendAsync(new EmailMessage(integrationEvent.BuyerEmail, BuildSubject(integrationEvent), BuildBody(integrationEvent)), cancellationToken);

        logger.LogOrderStatusEmailSent(integrationEvent.OrderStatus, integrationEvent.OrderId);
    }

    private static string BuildSubject(OrderStatusChangedIntegrationEvent integrationEvent)
        => integrationEvent.OrderStatus == OrderStatus.Submitted.Name
            ? $"We received your order #{integrationEvent.OrderId}"
            : $"Your order #{integrationEvent.OrderId} is now {integrationEvent.OrderStatus}";

    private static string BuildBody(OrderStatusChangedIntegrationEvent integrationEvent)
    {
        var culture = CultureInfo.InvariantCulture;
        var html = new StringBuilder();

        html.Append(culture, $"<p>Order <strong>#{integrationEvent.OrderId}</strong> placed on {integrationEvent.OrderDate:yyyy-MM-dd HH:mm} UTC ")
            .Append(culture, $"is now <strong>{WebUtility.HtmlEncode(integrationEvent.OrderStatus)}</strong>.</p>")
            .Append("<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\">")
            .Append("<tr><th align=\"left\">Product</th><th>Units</th><th>Unit price</th></tr>");

        foreach (var item in integrationEvent.Items)
        {
            html.Append(culture, $"<tr><td>{WebUtility.HtmlEncode(item.ProductName)}</td><td align=\"right\">{item.Units}</td>")
                .Append(culture, $"<td align=\"right\">{item.UnitPrice:0.00}</td></tr>");
        }

        html.Append(culture, $"</table><p>Total: <strong>{integrationEvent.Total:0.00}</strong></p>");

        return html.ToString();
    }
}
