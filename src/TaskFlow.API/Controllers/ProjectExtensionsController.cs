using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.API.Filters;
using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api")]
public class ProjectExtensionsController : ApiControllerBase
{
    private readonly IProjectExtensionService _extensions;

    public ProjectExtensionsController(IProjectExtensionService extensions)
    {
        _extensions = extensions;
    }

    [HttpGet("projects/{projectId:int}/extension-requests")]
    public async Task<IActionResult> ListForProject(int projectId, CancellationToken ct)
        => Handle(await _extensions.ListByProjectAsync(projectId, ct));

    [Idempotent]
    [HttpPost("projects/{projectId:int}/extension-requests")]
    public async Task<IActionResult> Create(int projectId, [FromBody] CreateExtensionRequest request, CancellationToken ct)
        => HandleCreated(await _extensions.CreateAsync(projectId, request, ct), r => $"/api/projects/{projectId}/extension-requests");

    [Authorize(Roles = "Admin")]
    [HttpGet("extension-requests/pending")]
    public async Task<IActionResult> ListPending([FromQuery] PaginationParams pagination, CancellationToken ct)
        => Handle(await _extensions.ListPendingAsync(pagination, ct));

    [Authorize(Roles = "Admin")]
    [HttpPost("extension-requests/{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] DecideExtensionRequest request, CancellationToken ct)
        => Handle(await _extensions.ApproveAsync(id, request, ct));

    [Authorize(Roles = "Admin")]
    [HttpPost("extension-requests/{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] DecideExtensionRequest request, CancellationToken ct)
        => Handle(await _extensions.RejectAsync(id, request, ct));
}
