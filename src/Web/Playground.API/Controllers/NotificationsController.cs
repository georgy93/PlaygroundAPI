namespace Playground.API.Controllers;

using Infrastructure.Notifications;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Net.Mime;
using System.Security.Claims;

public sealed class NotificationsController(NotificationStreams streams) : BaseController
{
    /// <summary>
    /// Streams the signed-in user's notifications as server-sent events
    /// </summary>
    /// <remarks>
    /// A <c>connected</c> event comes first, then an <c>order-changed</c> event whenever an order placed with the user's email changes.
    /// Nothing is replayed: notifications sent while the stream is closed are lost.
    /// </remarks>
    [HttpGet(ApiRoutes.Notifications.Stream)]
    [Produces(MediaTypeNames.Text.EventStream)]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, MediaTypeNames.Text.EventStream)]
    public ServerSentEventsResult<string> StreamAsync(CancellationToken cancellationToken)
        => TypedResults.ServerSentEvents(streams.OpenAsync(User.FindFirstValue(ClaimTypes.Email), cancellationToken));
}
