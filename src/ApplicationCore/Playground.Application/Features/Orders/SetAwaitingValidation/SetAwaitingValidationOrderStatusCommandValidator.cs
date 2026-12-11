namespace Playground.Application.Features.Orders.SetAwaitingValidation;

using FluentValidation;

public sealed class SetAwaitingValidationOrderStatusCommandValidator : BaseValidator<SetAwaitingValidationOrderStatusCommand>
{
    public SetAwaitingValidationOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderNumber).GreaterThan(0);
    }
}
