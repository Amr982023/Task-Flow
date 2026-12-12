using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.Application.DTOs.Activity;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/activity-logs")]
public class ActivityLogsController : ApiControllerBase
{
    private readonly IActivityLogService _activity;

    public ActivityLogsController(IActivityLogService activity)
    {
        _activity = activity;
    }

    /// <summary>Admin: any filter. Project Manager / Team Leader: only with a projectId of their own project.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] ActivityLogQuery query, CancellationToken ct)
        => Handle(await _activity.SearchAsync(query, ct));
}
