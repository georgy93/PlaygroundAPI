namespace Playground.Application.Commands;

using FluentValidation;
using Playground.FluentValidations;

public class CreateOrderCommandValidator : BaseValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.UserName).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty();
        RuleFor(x => x.LastName).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress();

        RuleFor(x => x.ShippingAddress).NotNull().SetValidator(new AddressDtoValidator());
        RuleFor(x => x.BillingAddress).NotNull().SetValidator(new AddressDtoValidator());

        RuleFor(x => x.CardNumber).NotEmpty().Length(12, 19);
        RuleFor(x => x.CardHolderName).NotEmpty();
        RuleFor(x => x.CardSecurityNumber).NotEmpty().Length(3, 4);
        RuleFor(x => x.CardTypeId).Must(id => CardType.TryFromValue(id, out _)).WithMessage("Invalid card type.");

        RuleFor(x => x.OrderItems).NotEmpty().WithMessage("Order must contain at least one item.");
        RuleForEach(x => x.OrderItems).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).GreaterThan(0);
            item.RuleFor(i => i.ProductName).NotEmpty();
            item.RuleFor(i => i.UnitPrice).GreaterThanOrEqualTo(0);
            item.RuleFor(i => i.Discount).GreaterThanOrEqualTo(0);
            item.RuleFor(i => i.Units).GreaterThan(0);
            item.RuleFor(i => i.PictureUrl).NotEmpty().Must(url => Uri.TryCreate(url, UriKind.Absolute, out _)).WithMessage("PictureUrl must be an absolute URL.");
        });
    }

    private sealed class AddressDtoValidator : AbstractValidator<AddressDto>
    {
        public AddressDtoValidator()
        {
            RuleFor(x => x.Street).NotEmpty();
            RuleFor(x => x.City).NotEmpty();
            RuleFor(x => x.Country).NotEmpty();
            RuleFor(x => x.ZipCode).NotEmpty();
        }
    }
}
