using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Domain.Common;

namespace TaskFlow.Application.Interfaces.Services;

public interface IProjectService
{
    Task<Result<PagedResult<ProjectListItemDto>>> ListAsync(ProjectQuery query, CancellationToken cancellationToken = default);
    Task<Result<ProjectDto>> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<ProjectDto>> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProjectDto>> UpdateAsync(int id, UpdateProjectRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProjectDto>> ArchiveAsync(int id, ProjectActionRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProjectDto>> ReactivateAsync(int id, ProjectActionRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProjectDto>> CompleteAsync(int id, CompleteProjectRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
