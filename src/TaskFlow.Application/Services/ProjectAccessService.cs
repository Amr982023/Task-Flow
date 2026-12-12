using TaskFlow.Application.Caching;
using TaskFlow.Application.Common;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class ProjectAccessService : IProjectAccessService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ICacheService _cache;

    public ProjectAccessService(IUnitOfWork uow, ICurrentUserService currentUser, ICacheService cache)
    {
        _uow = uow;
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<Result<ProjectContext>> GetContextAsync(int projectId, CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not { } userId) return CommonErrors.Unauthenticated;

        var project = await GetBasicsAsync(projectId, cancellationToken);
        if (project is null) return ProjectErrors.NotFound;

        // Admin is a system-level role: full access to every project, no membership needed.
        if (_currentUser.IsAdmin)
            return new ProjectContext(project.Id, project.Name, project.Status, project.HasManager, userId, true, null);

        var role = await GetMemberRoleAsync(projectId, userId, cancellationToken);
        if (role is null) return ProjectMemberErrors.NotAMember;

        return new ProjectContext(project.Id, project.Name, project.Status, project.HasManager, userId, false, role);
    }

    public async Task<ProjectRole?> GetMemberRoleAsync(int projectId, int userId, CancellationToken cancellationToken = default)
    {
        var entry = await _cache.GetOrCreateAsync(
            CacheKeys.MemberRole(projectId, userId),
            async ct => new MemberRoleEntry(await _uow.ProjectMembers.GetActiveRoleAsync(projectId, userId, ct)),
            cancellationToken: cancellationToken);

        return entry?.Role;
    }

    public async Task InvalidateAsync(int projectId, int? userId = null, CancellationToken cancellationToken = default)
    {
        await _cache.RemoveAsync(CacheKeys.ProjectBasics(projectId), cancellationToken);

        if (userId is { } id)
            await _cache.RemoveAsync(CacheKeys.MemberRole(projectId, id), cancellationToken);
    }

    private Task<ProjectBasics?> GetBasicsAsync(int projectId, CancellationToken cancellationToken)
        => _cache.GetOrCreateAsync(
            CacheKeys.ProjectBasics(projectId),
            async ct =>
            {
                var project = await _uow.Projects.GetByIdAsync(projectId, ct);
                if (project is null) return null;

                var hasManager = await _uow.ProjectMembers.CountActiveByRoleAsync(projectId, ProjectRole.ProjectManager, ct) > 0;
                return new ProjectBasics(project.Id, project.Name, project.Status, hasManager);
            },
            cancellationToken: cancellationToken);
}

/// <summary>What is cached about a project (the same for every user).</summary>
internal sealed record ProjectBasics(int Id, string Name, ProjectStatus Status, bool HasManager);

/// <summary>What is cached about a user in a project. A class, so that "no role" can be cached too.</summary>
internal sealed record MemberRoleEntry(ProjectRole? Role);
