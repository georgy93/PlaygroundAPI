namespace Playground.API.Controllers;

using Infrastructure.Notifications;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Net.Mime;
using System.Security.Claims;

public sealed class NotificationsController(NotificationStreams streams) : BaseController
{
    [HttpGet(ApiRoutes.Notifications.Stream)]
    [Produces(MediaTypeNames.Text.EventStream)]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, MediaTypeNames.Text.EventStream)]
    public ServerSentEventsResult<string> StreamAsync(CancellationToken cancellationToken)
    {
        var email = User.FindFirstValue(ClaimTypes.Email);

        var stream = streams.OpenAsync(email, cancellationToken);

        return TypedResults.ServerSentEvents(stream);
    }
}