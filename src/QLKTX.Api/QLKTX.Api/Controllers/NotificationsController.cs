using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Notifications.DTOs;
using QLKTX.Application.Notifications.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> GetMy(
        [FromQuery] NotificationPagedRequest request, CancellationToken cancellationToken = default)
    {
        return Ok(await _notificationService.GetMyAsync(GetUserId(), request, cancellationToken));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountDto>> GetUnreadCount(CancellationToken cancellationToken = default)
    {
        var count = await _notificationService.GetUnreadCountAsync(GetUserId(), cancellationToken);
        return Ok(new UnreadCountDto { Unread = count });
    }

    [HttpPut("{id:int}/read")]
    public async Task<ActionResult<Result>> MarkRead(int id, CancellationToken cancellationToken = default)
    {
        var result = await _notificationService.MarkReadAsync(GetUserId(), id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpPut("read-all")]
    public async Task<ActionResult<Result>> MarkAllRead(CancellationToken cancellationToken = default)
    {
        return Ok(await _notificationService.MarkAllReadAsync(GetUserId(), cancellationToken));
    }

    private int GetUserId()
    {
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? "0";

        return int.TryParse(value, out var id) ? id : 0;
    }
}
