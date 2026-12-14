namespace Playground.Domain.Entities.Aggregates.OrderAggregate;

using Events;

public class Order : AggregateRootBase<SnowflakeId>
{
    private readonly HashSet<OrderItem> _orderItems;

    private string _description;
    private bool _isDraft;

    private Order()
    {
        _orderItems = [];
        _isDraft = false;
    }

    internal Order(SnowflakeId id, TimeProvider timeProvider, Address shippingAddress, Address billingAddress, long buyerId, FullName buyerName, string username,
        string buyerEmail, PaymentMethod paymentMethod)
        : this()
    {
        Id = Guard.Against.Default(id);
        ShippingAddress = Guard.Against.Null(shippingAddress);
        BillingAddress = Guard.Against.Null(billingAddress);
        OrderDate = Guard.Against.Null(timeProvider).GetUtcNow().UtcDateTime;
        BuyerId = buyerId;
        BuyerEmail = Guard.Against.InvalidEmail(buyerEmail, nameof(buyerEmail));
        PaymentMethodId = Guard.Against.Null(paymentMethod).Id;

        ChangeStatus(OrderStatus.Submitted);
        AddOrderStartedDomainEvent(buyerId, buyerName, paymentMethod);
    }

    public static Order NewDraft() => new() { _isDraft = true };

    public static Order New(SnowflakeId id, TimeProvider timeProvider, Address shippingAddress, Address billingAddress, long buyerId, FullName buyerName,
        string username, string buyerEmail, PaymentMethod paymentMethod)
        => new(id, timeProvider, shippingAddress, billingAddress, buyerId, buyerName, username, buyerEmail, paymentMethod);

    public long BuyerId { get; private set; }

    public string BuyerEmail { get; private set; }

    public long PaymentMethodId { get; private set; }

    public Address ShippingAddress { get; private set; }

    public Address BillingAddress { get; private set; }

    public DateTime OrderDate { get; private set; }

    public OrderStatus OrderStatus { get; private set; }

    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

    public decimal GetTotal() => _orderItems.Sum(orderItem => orderItem.GetTotalWithoutDiscount());

    public void SetBuyerAndPaymentMethod(long buyerId, long paymentMethodId)
    {
        PaymentMethodId = paymentMethodId;
        BuyerId = buyerId;
    }

    public void AddOrderItem(int productId, string productName, decimal unitPrice, decimal discount, Uri pictureUrl, int units = 1)
    {
        var orderItem = _orderItems.SingleOrDefault(o => o.ProductId == productId);
        if (orderItem is null)
        {
            orderItem = new OrderItem(productId, productName, unitPrice, discount, pictureUrl, units);
            _orderItems.Add(orderItem);
            AddOrderChangedDomainEvent();

            return;
        }

        if (discount > orderItem.Discount)
            orderItem.SetNewDiscount(discount);

        orderItem.AddUnits(units);
        AddOrderChangedDomainEvent();
    }

    public void SetAwaitingValidationStatus()
    {
        if (!CanChangeStatusTo(OrderStatus.AwaitingValidation, OrderStatus.Submitted))
            return;

        ChangeStatus(OrderStatus.AwaitingValidation);

        AddDomainEvent(new OrderStatusChangedToAwaitingValidationDomainEvent(this));
        AddOrderChangedDomainEvent();
    }

    public void SetStockConfirmedStatus()
    {
        if (!CanChangeStatusTo(OrderStatus.StockConfirmed, OrderStatus.AwaitingValidation))
            return;

        ChangeStatus(OrderStatus.StockConfirmed);
        _description = "All the items were confirmed with available stock.";

        AddDomainEvent(new OrderStatusChangedToStockConfirmedDomainEvent(this));
        AddOrderChangedDomainEvent();
    }

    public void SetPaidStatus()
    {
        if (!CanChangeStatusTo(OrderStatus.Paid, OrderStatus.StockConfirmed))
            return;

        ChangeStatus(OrderStatus.Paid);
        _description = "The payment was performed at a simulated \"American Bank checking bank account ending on XX35071\"";

        AddDomainEvent(new OrderStatusChangedToPaidDomainEvent(this));
        AddOrderChangedDomainEvent();
    }

    public void SetShippedStatus()
    {
        if (!CanChangeStatusTo(OrderStatus.Shipped, OrderStatus.Paid))
            return;

        ChangeStatus(OrderStatus.Shipped);
        _description = "The order was shipped.";

        AddDomainEvent(new OrderShippedDomainEvent(this));
        AddOrderChangedDomainEvent();
    }

    public void SetCancelledStatus()
    {
        if (!CanChangeStatusTo(OrderStatus.Cancelled, OrderStatus.Submitted, OrderStatus.AwaitingValidation, OrderStatus.StockConfirmed))
            return;

        ChangeStatus(OrderStatus.Cancelled);
        _description = $"The order was cancelled.";

        AddDomainEvent(new OrderCancelledDomainEvent(this));
        AddOrderChangedDomainEvent();
    }

    public void SetCancelledStatusWhenStockIsRejected(IEnumerable<int> orderStockRejectedItems)
    {
        if (!CanChangeStatusTo(OrderStatus.Cancelled, OrderStatus.AwaitingValidation))
            return;

        ChangeStatus(OrderStatus.Cancelled);

        var itemsStockRejectedProductNames = OrderItems
            .Where(orderItem => orderStockRejectedItems.Contains(orderItem.ProductId))
            .Select(orderItem => orderItem.ProductName);

        var itemsStockRejectedDescription = string.Join(", ", itemsStockRejectedProductNames);

        _description = $"The product items don't have stock: ({itemsStockRejectedDescription}).";

        AddDomainEvent(new OrderCancelledDomainEvent(this));
        AddOrderChangedDomainEvent();
    }

    // Already having the status is not an error: the same command or message can arrive more than once.
    private bool CanChangeStatusTo(OrderStatus newStatus, params OrderStatus[] allowedCurrentStatuses)
    {
        if (OrderStatus == newStatus)
            return false;

        if (!allowedCurrentStatuses.Contains(OrderStatus))
            throw new OrderStatusChangeException(OrderStatus, newStatus);

        return true;
    }

    private void ChangeStatus(OrderStatus newStatus)
    {
        OrderStatus = newStatus;

        AddDomainEvent(new OrderStatusChangedDomainEvent(this, newStatus));
    }

    private void AddOrderStartedDomainEvent(long buyerId, string buyerName, PaymentMethod paymentMethod)
    {
        var orderStartedDomainEvent = new OrderStartedDomainEvent(this, buyerId.ToString(), buyerName, paymentMethod.CardType.Value,
                                                                  paymentMethod.CardNumber, paymentMethod.SecurityNumber,
                                                                  paymentMethod.CardHolderName, paymentMethod.Expiration);

        AddDomainEvent(orderStartedDomainEvent);
    }

    private void AddOrderChangedDomainEvent()
    {
        if (!DomainEvents.OfType<OrderChangedDomainEvent>().Any())
            AddDomainEvent(new OrderChangedDomainEvent(this));
    }
}