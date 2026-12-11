namespace Playground.Application.Features.Orders.SetStockConfirmed;

using FluentValidation;

public sealed class SetStockConfirmedOrderStatusCommandValidator : BaseValidator<SetStockConfirmedOrderStatusCommand>
{
    public SetStockConfirmedOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderNumber).GreaterThan(0);
    }
}
