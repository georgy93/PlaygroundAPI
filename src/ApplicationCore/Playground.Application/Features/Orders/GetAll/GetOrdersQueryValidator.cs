namespace Playground.Application.Features.Orders.GetAll;

using Domain.Entities.Aggregates.OrderAggregate;
using FluentValidation;

public sealed class GetOrdersQueryValidator : BaseValidator<GetOrdersQuery>
{
    public GetOrdersQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(GetOrdersQuery.MaxSearchLength);

        RuleFor(x => x.Status)
            .Must(status => OrderStatus.TryFromName(status, ignoreCase: true, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage($"Unknown status. Valid values: {string.Join(", ", OrderStatus.List.Select(s => s.Name))}.");

        RuleFor(x => x.PageNumber).GreaterThan(0);

        RuleFor(x => x.PageSize).InclusiveBetween(1, GetOrdersQuery.MaxPageSize);
    }
}