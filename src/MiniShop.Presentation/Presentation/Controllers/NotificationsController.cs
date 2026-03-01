using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Notifications.Commands;
using MiniShop.Application.Features.Notifications.Queries;

namespace MiniShop.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NotificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedNotificationDTO>> GetNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var (userId, role) = GetUserClaims();
        var result = await _mediator.Send(new GetNotificationsQuery
        {
            UserId = userId,
            UserRole = role,
            Page = page,
            PageSize = Math.Clamp(pageSize, 1, 100)
        });
        return Ok(result);
    }

    [HttpPut("{id}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var (userId, role) = GetUserClaims();
        var result = await _mediator.Send(new MarkNotificationReadCommand
        {
            NotificationId = id,
            UserId = userId,
            UserRole = role
        });
        if (!result) return NotFound();
        return NoContent();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var (userId, role) = GetUserClaims();
        var count = await _mediator.Send(new MarkAllNotificationsReadCommand
        {
            UserId = userId,
            UserRole = role
        });
        return Ok(new { MarkedAsRead = count });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteNotification(int id)
    {
        var (userId, role) = GetUserClaims();
        await _mediator.Send(new DeleteNotificationCommand
        {
            NotificationId = id,
            UserId = userId,
            UserRole = role
        });
        return NoContent();
    }

    // H1: removed broad try/catch — exceptions propagate to ExceptionHandlingMiddleware
    // M1: int.TryParse guards against malformed JWT claims
    private (int UserId, string Role) GetUserClaims()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? throw new UnauthorizedAccessException("UserId claim missing");
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
        if (!int.TryParse(userIdStr, out var userId))
            throw new UnauthorizedAccessException("Invalid UserId claim.");
        return (userId, role);
    }
}
