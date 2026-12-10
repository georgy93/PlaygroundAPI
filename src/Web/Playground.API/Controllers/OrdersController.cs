namespace Playground.API.Controllers;

using Application.Queries.GetOrderByIdQuery;

public class OrdersController : BaseController
{
    [HttpGet("{orderId:int}")]
    [ProducesResponseType(typeof(GetOrderByIdQueryResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<GetOrderByIdQueryResult> GetOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        return await Mediator.Send(new GetOrderByIdQuery(orderId), cancellationToken);
    }
}