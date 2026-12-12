using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/dashboard")]
public class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboards;

    public DashboardController(IDashboardService dashboards)
    {
        _dashboards = dashboards;
    }

    [HttpGet("admin")]
    public async Task<IActionResult> Admin(CancellationToken ct)
        => Handle(await _dashboards.GetAdminAsync(ct));

    [HttpGet("projects/{projectId:int}")]
    public async Task<IActionResult> Project(int projectId, CancellationToken ct)
        => Handle(await _dashboards.GetProjectAsync(projectId, ct));

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
        => Handle(await _dashboards.GetMineAsync(ct));
}
