namespace Playground.API.Swagger.Examples;

using Application.Features.Orders.Create;
using Application.Common.Dtos;
using Domain.Entities.Aggregates.BuyerAggregate;

public class CreateOrderCommandExample(TimeProvider timeProvider) : IExamplesProvider<CreateOrderCommand>
{
    public CreateOrderCommand GetExamples()
    {
        var address = new AddressDto
        {
            Street = "12 Vitosha Blvd",
            City = "Sofia",
            State = "Sofia City",
            Country = "Bulgaria",
            ZipCode = "1000"
        };

        return new CreateOrderCommand
        {
            UserId = 1,
            UserName = "john.smith",
            FirstName = "John",
            Surname = "Michael",
            LastName = "Smith",
            Email = "john.smith@example.com",
            ShippingAddress = address,
            BillingAddress = address,
            CardTypeId = CardType.Visa.Value,
            CardNumber = "4111111111111111",
            CardHolderName = "JOHN SMITH",
            CardSecurityNumber = "123",
            CardExpiration = timeProvider.GetUtcNow().UtcDateTime.Date.AddYears(3),
            OrderItems =
            [
                new OrderItemDto
                {
                    ProductId = 1,
                    ProductName = "Clean Architecture (book)",
                    UnitPrice = 34.90m,
                    Discount = 0m,
                    Units = 2,
                    PictureUrl = "https://example.com/images/products/1.png"
                },
                new OrderItemDto
                {
                    ProductId = 7,
                    ProductName = "Coffee mug",
                    UnitPrice = 12.50m,
                    Discount = 2.50m,
                    Units = 1,
                    PictureUrl = "https://example.com/images/products/7.png"
                }
            ]
        };
    }
}
