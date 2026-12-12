using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.API.Filters;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api")]
public class TasksController : ApiControllerBase
{
    private readonly ITaskService _tasks;
    private readonly ITaskDependencyService _dependencies;

    public TasksController(ITaskService tasks, ITaskDependencyService dependencies)
    {
        _tasks = tasks;
        _dependencies = dependencies;
    }

    [HttpGet("projects/{projectId:int}/tasks")]
    public async Task<IActionResult> ListByProject(int projectId, [FromQuery] TaskQuery query, CancellationToken ct)
        => Handle(await _tasks.ListByProjectAsync(projectId, query, ct));

    /// <summary>Send an Idempotency-Key header so a retry never creates the task twice.</summary>
    [Idempotent]
    [HttpPost("projects/{projectId:int}/tasks")]
    public async Task<IActionResult> Create(int projectId, [FromBody] CreateTaskRequest request, CancellationToken ct)
        => HandleCreated(await _tasks.CreateAsync(projectId, request, ct), task => $"/api/tasks/{task.Id}");

    [HttpGet("tasks/mine")]
    public async Task<IActionResult> ListMine([FromQuery] TaskQuery query, CancellationToken ct)
        => Handle(await _tasks.ListMineAsync(query, ct));

    [HttpGet("tasks/{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
        => Handle(await _tasks.GetAsync(id, ct));

    [HttpPut("tasks/{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
        => Handle(await _tasks.UpdateAsync(id, request, ct));

    [HttpPut("tasks/{id:int}/assignees")]
    public async Task<IActionResult> ChangeAssignees(int id, [FromBody] ChangeAssigneesRequest request, CancellationToken ct)
        => Handle(await _tasks.ChangeAssigneesAsync(id, request, ct));

    [HttpPost("tasks/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, [FromBody] ReasonRequest request, CancellationToken ct)
        => Handle(await _tasks.CancelAsync(id, request, ct));

    [HttpDelete("tasks/{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromBody] ReasonRequest request, CancellationToken ct)
        => Handle(await _tasks.DeleteAsync(id, request, ct));

    [HttpGet("tasks/{id:int}/history")]
    public async Task<IActionResult> History(int id, CancellationToken ct)
        => Handle(await _tasks.GetHistoryAsync(id, ct));

    [HttpPost("tasks/{id:int}/dependencies")]
    public async Task<IActionResult> AddDependency(int id, [FromBody] AddDependencyRequest request, CancellationToken ct)
        => Handle(await _dependencies.AddAsync(id, request, ct));

    [HttpDelete("tasks/{id:int}/dependencies/{predecessorTaskId:int}")]
    public async Task<IActionResult> RemoveDependency(int id, int predecessorTaskId, CancellationToken ct)
        => Handle(await _dependencies.RemoveAsync(id, predecessorTaskId, ct));
}
