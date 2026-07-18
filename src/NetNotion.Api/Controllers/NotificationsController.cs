using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Notifications;

namespace NetNotion.Api.Controllers;

public sealed class NotificationsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> List(CancellationToken cancellationToken)
        => Ok(await Sender.Send(new ListNotificationsQuery(), cancellationToken));
}
