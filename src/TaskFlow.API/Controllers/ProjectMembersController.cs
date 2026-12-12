using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.API.Filters;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/projects/{projectId:int}/members")]
public class ProjectMembersController : ApiControllerBase
{
    private readonly IProjectMemberService _members;

    public ProjectMembersController(IProjectMemberService members)
    {
        _members = members;
    }

    [HttpGet]
    public async Task<IActionResult> List(int projectId, [FromQuery] bool includeInactive, CancellationToken ct)
        => Handle(await _members.GetMembersAsync(projectId, includeInactive, ct));

    [Idempotent]
    [HttpPost]
    public async Task<IActionResult> Add(int projectId, [FromBody] AddProjectMemberRequest request, CancellationToken ct)
        => HandleCreated(await _members.AddAsync(projectId, request, ct), member => $"/api/projects/{projectId}/members/{member.UserId}");

    [HttpPut("{userId:int}/role")]
    public async Task<IActionResult> ChangeRole(int projectId, int userId, [FromBody] ChangeMemberRoleRequest request, CancellationToken ct)
        => Handle(await _members.ChangeRoleAsync(projectId, userId, request, ct));

    [HttpDelete("{userId:int}")]
    public async Task<IActionResult> Remove(int projectId, int userId, CancellationToken ct)
        => Handle(await _members.RemoveAsync(projectId, userId, ct));

    /// <summary>Admin only: replaces the Project Manager (the previous one is removed from the project).</summary>
    [HttpPut("/api/projects/{projectId:int}/manager")]
    public async Task<IActionResult> ReplaceManager(int projectId, [FromBody] ReplaceProjectManagerRequest request, CancellationToken ct)
        => Handle(await _members.ReplaceManagerAsync(projectId, request, ct));

    /// <summary>Admin only: moves a member to another project.</summary>
    [HttpPost("{userId:int}/transfer")]
    public async Task<IActionResult> Transfer(int projectId, int userId, [FromBody] TransferMemberRequest request, CancellationToken ct)
        => Handle(await _members.TransferAsync(projectId, userId, request, ct));
}
