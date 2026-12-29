#region
using ErpSystem.API.Helper;
using ErpSystem.Application.Common.Models;
using ErpSystem.Application.Features.Notifications.Commands;
using ErpSystem.Application.Features.Notifications.DTOs;
using ErpSystem.Application.Features.Notifications.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ErpSystem.API.Controllers;

// The bell. Any signed-in person, and always their own messages.
[ApiController]
[Authorize]
[ResponseCache(NoStore = true)]   // the browser must not keep it: the next person on this PC has other messages
public class NotificationsController : ControllerBase
{
    private readonly ISender _sender;

    public NotificationsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet(BaseRouter.MeRouter.Notifications)]
    public async Task<ActionResult<ApiResponse<PagedResult<NotificationResponse>>>> GetPage([FromQuery] GetMyNotificationsQuery query, CancellationToken cancellationToken)
    {
        var page = await _sender.Send(query, cancellationToken);
        return Ok(new ApiResponse<PagedResult<NotificationResponse>> { Data = page, Success = true });
    }

    // The screen asks for this every 20 seconds. It does not touch the refresh token, so it can't keep a session alive.
    [HttpGet(BaseRouter.MeRouter.UnreadCount)]
    public async Task<ActionResult<ApiResponse<int>>> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await _sender.Send(new GetMyUnreadCountQuery(), cancellationToken);
        return Ok(new ApiResponse<int> { Data = count, Success = true });
    }

    [HttpPost(BaseRouter.MeRouter.ReadNotification)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Read(long id, CancellationToken cancellationToken)
    {
        await _sender.Send(new ReadNotificationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost(BaseRouter.MeRouter.ReadAllNotifications)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReadAll(CancellationToken cancellationToken)
    {
        await _sender.Send(new ReadAllNotificationsCommand(), cancellationToken);
        return NoContent();
    }
}
