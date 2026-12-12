using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.API.Common;
using TaskFlow.API.Filters;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.API.Controllers;

[Route("api/projects")]
public class ProjectsController : ApiControllerBase
{
    private readonly IProjectService _projects;

    public ProjectsController(IProjectService projects)
    {
        _projects = projects;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ProjectQuery query, CancellationToken ct)
        => Handle(await _projects.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
        => Handle(await _projects.GetAsync(id, ct));

    [Authorize(Roles = "Admin")]
    [Idempotent]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProjectRequest request, CancellationToken ct)
        => HandleCreated(await _projects.CreateAsync(request, ct), project => $"/api/projects/{project.Id}");

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProjectRequest request, CancellationToken ct)
        => Handle(await _projects.UpdateAsync(id, request, ct));

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id, [FromBody] ProjectActionRequest request, CancellationToken ct)
        => Handle(await _projects.ArchiveAsync(id, request, ct));

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/reactivate")]
    public async Task<IActionResult> Reactivate(int id, [FromBody] ProjectActionRequest request, CancellationToken ct)
        => Handle(await _projects.ReactivateAsync(id, request, ct));

    /// <summary>Explicit project completion (Project Manager or Admin).</summary>
    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> Complete(int id, [FromBody] CompleteProjectRequest request, CancellationToken ct)
        => Handle(await _projects.CompleteAsync(id, request, ct));

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => Handle(await _projects.DeleteAsync(id, ct));
}
