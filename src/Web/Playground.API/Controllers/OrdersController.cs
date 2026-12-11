namespace Playground.API.Controllers;

using Application.Commands;
using Application.Queries.GetOrderByIdQuery;

public class OrdersController : BaseController
{
    private const string GetOrderRouteName = "GetOrder";

    [HttpGet(ApiRoutes.Orders.Get, Name = GetOrderRouteName)]
    [ProducesResponseType(typeof(GetOrderByIdQueryResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<GetOrderByIdQueryResult> GetOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        return await Mediator.Send(new GetOrderByIdQuery(orderId), cancellationToken);
    }

    [HttpPost(ApiRoutes.Orders.Create)]
    [ProducesResponseType(typeof(int), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PlaceOrderAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var orderId = await Mediator.Send(command, cancellationToken);

        return CreatedAtRoute(GetOrderRouteName, new { orderId }, orderId);
    }
}
