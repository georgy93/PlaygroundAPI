namespace Playground.Application.Features.Orders.SetStockRejected;

using FluentValidation;

public sealed class SetStockRejectedOrderStatusCommandValidator : BaseValidator<SetStockRejectedOrderStatusCommand>
{
    public SetStockRejectedOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderNumber).GreaterThan(0);
        RuleFor(x => x.OrderStockItems).NotEmpty().WithMessage("At least one rejected product id is required.");
        RuleForEach(x => x.OrderStockItems).GreaterThan(0);
    }
}
