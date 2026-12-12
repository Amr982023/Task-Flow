using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.API.Filters;
using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Tasks;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api")]
public class TaskCommentsController : ApiControllerBase
{
    private readonly ITaskCommentService _comments;

    public TaskCommentsController(ITaskCommentService comments)
    {
        _comments = comments;
    }

    [HttpGet("tasks/{taskId:int}/comments")]
    public async Task<IActionResult> List(int taskId, [FromQuery] PaginationParams pagination, CancellationToken ct)
        => Handle(await _comments.ListAsync(taskId, pagination, ct));

    [Idempotent]
    [HttpPost("tasks/{taskId:int}/comments")]
    public async Task<IActionResult> Add(int taskId, [FromBody] CreateCommentRequest request, CancellationToken ct)
        => HandleCreated(await _comments.AddAsync(taskId, request, ct), c => $"/api/tasks/{taskId}/comments");

    [HttpDelete("comments/{commentId:int}")]
    public async Task<IActionResult> Delete(int commentId, CancellationToken ct)
        => Handle(await _comments.DeleteAsync(commentId, ct));
}
