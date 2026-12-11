namespace Playground.Application.Features.Orders.Cancel;

using FluentValidation;

public sealed class CancelOrderCommandValidator : BaseValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(x => x.OrderNumber).GreaterThan(0);
    }
}
