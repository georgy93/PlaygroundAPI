namespace Playground.Application.Features.Orders.CreateDraft;

using FluentValidation;

public sealed class CreateOrderDraftCommandValidator : BaseValidator<CreateOrderDraftCommand>
{
    public CreateOrderDraftCommandValidator()
    {
        RuleFor(x => x.Items).NotEmpty().WithMessage("The draft must contain at least one item.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).GreaterThan(0);
            item.RuleFor(i => i.ProductName).NotEmpty();
            item.RuleFor(i => i.UnitPrice).GreaterThanOrEqualTo(0);
            item.RuleFor(i => i.Quantity).GreaterThan(0);
            item.RuleFor(i => i.PictureUrl).NotEmpty().Must(url => Uri.TryCreate(url, UriKind.Absolute, out _)).WithMessage("PictureUrl must be an absolute URL.");
        });
    }
}
