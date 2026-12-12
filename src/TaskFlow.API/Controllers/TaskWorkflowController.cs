using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api")]
public class TaskWorkflowController : ApiControllerBase
{
    private readonly ITaskWorkflowService _workflow;

    public TaskWorkflowController(ITaskWorkflowService workflow)
    {
        _workflow = workflow;
    }

    /// <summary>Employee: Assigned -> In Progress.</summary>
    [HttpPost("tasks/{id:int}/start")]
    public async Task<IActionResult> Start(int id, [FromBody] TaskActionRequest request, CancellationToken ct)
        => Handle(await _workflow.StartAsync(id, request, ct));

    /// <summary>Employee: In Progress -> Under Review.</summary>
    [HttpPost("tasks/{id:int}/submit")]
    public async Task<IActionResult> Submit(int id, [FromBody] TaskActionRequest request, CancellationToken ct)
        => Handle(await _workflow.SubmitForReviewAsync(id, request, ct));

    /// <summary>Team Leader: Under Review -> Completed.</summary>
    [HttpPost("tasks/{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] TaskActionRequest request, CancellationToken ct)
        => Handle(await _workflow.ApproveAsync(id, request, ct));

    /// <summary>Team Leader: Under Review -> In Progress (a reason is required).</summary>
    [HttpPost("tasks/{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectTaskRequest request, CancellationToken ct)
        => Handle(await _workflow.RejectAsync(id, request, ct));

    /// <summary>Employee: rejects the assignment (a reason is required). A Team Leader handles it.</summary>
    [HttpPost("tasks/{id:int}/reject-assignment")]
    public async Task<IActionResult> RejectAssignment(int id, [FromBody] RejectAssignmentRequest request, CancellationToken ct)
        => Handle(await _workflow.RejectAssignmentAsync(id, request, ct));

    [HttpGet("projects/{projectId:int}/assignment-rejections")]
    public async Task<IActionResult> ListPendingRejections(int projectId, [FromQuery] PaginationParams pagination, CancellationToken ct)
        => Handle(await _workflow.ListPendingRejectionsAsync(projectId, pagination, ct));

    [HttpPost("assignment-rejections/{id:int}/handle")]
    public async Task<IActionResult> HandleRejection(int id, [FromBody] HandleRejectionRequest request, CancellationToken ct)
        => Handle(await _workflow.HandleRejectionAsync(id, request, ct));
}
