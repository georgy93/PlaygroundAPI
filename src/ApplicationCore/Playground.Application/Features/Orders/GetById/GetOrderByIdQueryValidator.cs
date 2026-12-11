namespace Playground.Application.Features.Orders.GetById;

using FluentValidation;

public sealed class GetOrderByIdQueryValidator : BaseValidator<GetOrderByIdQuery>
{
    public GetOrderByIdQueryValidator()
    {
        RuleFor(x => x.OrderId).GreaterThan(0);
    }
}
