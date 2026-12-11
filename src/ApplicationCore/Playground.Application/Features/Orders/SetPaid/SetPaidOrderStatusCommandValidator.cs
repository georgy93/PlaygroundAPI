namespace Playground.Application.Features.Orders.SetPaid;

using FluentValidation;

public sealed class SetPaidOrderStatusCommandValidator : BaseValidator<SetPaidOrderStatusCommand>
{
    public SetPaidOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderNumber).GreaterThan(0);
    }
}
