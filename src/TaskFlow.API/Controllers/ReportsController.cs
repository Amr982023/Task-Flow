using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.Application.DTOs.Dashboards;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/reports")]
public class ReportsController : ApiControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    [HttpGet("project-progress")]
    public async Task<IActionResult> ProjectProgress([FromQuery] ReportQuery query, CancellationToken ct)
        => Handle(await _reports.ProjectProgressAsync(query, ct));

    [HttpGet("task-status")]
    public async Task<IActionResult> TaskStatus([FromQuery] ReportQuery query, CancellationToken ct)
        => Handle(await _reports.TaskStatusAsync(query, ct));

    [HttpGet("overdue-tasks")]
    public async Task<IActionResult> OverdueTasks([FromQuery] OverdueReportQuery query, CancellationToken ct)
        => Handle(await _reports.OverdueTasksAsync(query, ct));

    [HttpGet("employee-completion")]
    public async Task<IActionResult> EmployeeCompletion([FromQuery] ReportQuery query, CancellationToken ct)
        => Handle(await _reports.EmployeeCompletionAsync(query, ct));

    [HttpGet("task-priority")]
    public async Task<IActionResult> TaskPriority([FromQuery] ReportQuery query, CancellationToken ct)
        => Handle(await _reports.TaskPriorityAsync(query, ct));
}
