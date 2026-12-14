namespace Playground.API.Controllers;

using Application.Common.Paging;
using Application.Features.Orders.Cancel;
using Application.Features.Orders.Create;
using Application.Features.Orders.CreateDraft;
using Application.Features.Orders.GetAll;
using Application.Features.Orders.SetAwaitingValidation;
using Application.Features.Orders.SetPaid;
using Application.Features.Orders.SetStockConfirmed;
using Application.Features.Orders.SetStockRejected;
using Application.Features.Orders.Ship;
using Application.Features.Orders.GetById;
using Behavior.Routing;
using Infrastructure.RateLimiting;
using MediatR;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using System.Collections.Generic;

public class OrdersController : BaseController
{
    private const string GetOrderRouteName = "GetOrder";

    /// <summary>
    /// Lists orders, newest first, one page at a time
    /// </summary>
    /// <remarks>
    /// The filters go in the JSON body; without a body the first page of all orders is returned.
    /// <c>search</c> matches the order number, buyer email, shipping address or a product name; <c>status</c> is a status name such as <c>Awaiting Validation</c>.
    /// </remarks>
    [HttpQuery(ApiRoutes.Orders.GetAll)]
    [EnableRateLimiting(RateLimitPolicies.OrdersRead)]
    [ProducesResponseType(typeof(PagedResult<GetOrdersQueryResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<PagedResult<GetOrdersQueryResult>> GetOrdersAsync([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] GetOrdersQuery query, CancellationToken cancellationToken)
        => await Mediator.Send(query ?? new GetOrdersQuery(), cancellationToken);

    [HttpGet(ApiRoutes.Orders.Get, Name = GetOrderRouteName)]
    [EnableRateLimiting(RateLimitPolicies.OrdersRead)]
    [ProducesResponseType(typeof(GetOrderByIdQueryResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<GetOrderByIdQueryResult> GetOrderAsync(long orderId, CancellationToken cancellationToken)
        => await Mediator.Send(new GetOrderByIdQuery(orderId), cancellationToken);

    [HttpPost(ApiRoutes.Orders.Create)]
    [ProducesResponseType(typeof(long), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PlaceOrderAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var orderId = await Mediator.Send(command, cancellationToken);

        return CreatedAtRoute(GetOrderRouteName, new { orderId }, orderId);
    }

    /// <summary>
    /// Prices a basket without placing an order
    /// </summary>
    [HttpPost(ApiRoutes.Orders.CreateDraft)]
    [ProducesResponseType(typeof(CreateOrderDraftCommandResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<CreateOrderDraftCommandResult> CreateOrderDraftAsync(CreateOrderDraftCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);

    /// <summary>
    /// Moves a submitted order to awaiting stock validation
    /// </summary>
    [HttpPost(ApiRoutes.Orders.SetAwaitingValidation)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetAwaitingValidationAsync(long orderId, CancellationToken cancellationToken)
        => await ChangeStatusAsync(new SetAwaitingValidationOrderStatusCommand(orderId), cancellationToken);

    /// <summary>
    /// Confirms that all the items of an order awaiting validation are in stock
    /// </summary>
    [HttpPost(ApiRoutes.Orders.SetStockConfirmed)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetStockConfirmedAsync(long orderId, CancellationToken cancellationToken)
        => await ChangeStatusAsync(new SetStockConfirmedOrderStatusCommand(orderId), cancellationToken);

    /// <summary>
    /// Cancels an order awaiting validation because some of its products are out of stock
    /// </summary>
    /// <param name="orderId">The order</param>
    /// <param name="rejectedProductIds">The ids of the products that are out of stock</param>
    /// <param name="cancellationToken">The request cancellation</param>
    [HttpPost(ApiRoutes.Orders.SetStockRejected)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetStockRejectedAsync(long orderId, [FromBody] IReadOnlyCollection<int> rejectedProductIds, CancellationToken cancellationToken)
        => await ChangeStatusAsync(new SetStockRejectedOrderStatusCommand { OrderNumber = orderId, OrderStockItems = rejectedProductIds }, cancellationToken);

    /// <summary>
    /// Marks an order with confirmed stock as paid
    /// </summary>
    [HttpPost(ApiRoutes.Orders.SetPaid)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetPaidAsync(long orderId, CancellationToken cancellationToken)
        => await ChangeStatusAsync(new SetPaidOrderStatusCommand(orderId), cancellationToken);

    /// <summary>
    /// Ships a paid order
    /// </summary>
    [HttpPost(ApiRoutes.Orders.Ship)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ShipOrderAsync(long orderId, CancellationToken cancellationToken)
        => await ChangeStatusAsync(new ShipOrderCommand(orderId), cancellationToken);

    /// <summary>
    /// Cancels an order that is not paid yet
    /// </summary>
    [HttpPost(ApiRoutes.Orders.Cancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelOrderAsync(long orderId, CancellationToken cancellationToken)
        => await ChangeStatusAsync(new CancelOrderCommand(orderId), cancellationToken);

    private async Task<IActionResult> ChangeStatusAsync(IRequest command, CancellationToken cancellationToken)
    {
        await Mediator.Send(command, cancellationToken);

        return NoContent();
    }
}