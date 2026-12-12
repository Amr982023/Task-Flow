using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.Application.DTOs.Notifications;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/notifications")]
public class NotificationsController : ApiControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] NotificationQuery query, CancellationToken ct)
        => Handle(await _notifications.ListAsync(query, ct));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
        => Handle(await _notifications.GetUnreadCountAsync(ct));

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
        => Handle(await _notifications.MarkReadAsync(id, ct));

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
        => Handle(await _notifications.MarkAllReadAsync(ct));

    [HttpGet("preferences")]
    public async Task<IActionResult> GetPreferences(CancellationToken ct)
        => Handle(await _notifications.GetPreferencesAsync(ct));

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateNotificationPreferencesRequest request, CancellationToken ct)
        => Handle(await _notifications.UpdatePreferencesAsync(request, ct));
}
