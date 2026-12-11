namespace Playground.Application.Features.Orders.Ship;

using FluentValidation;

public sealed class ShipOrderCommandValidator : BaseValidator<ShipOrderCommand>
{
    public ShipOrderCommandValidator()
    {
        RuleFor(x => x.OrderNumber).GreaterThan(0);
    }
}
