using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Interfaces.Repositories;
using TaskFlow.Domain.ReadModels;

namespace TaskFlow.Infrastructure.Persistence.Repositories;

public class ProjectMemberRepository : IProjectMemberRepository
{
    private readonly AppDbContext _context;

    public ProjectMemberRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<ProjectMember?> GetAsync(int projectId, int userId, CancellationToken cancellationToken = default)
        => _context.ProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, cancellationToken);

    public Task<ProjectRole?> GetActiveRoleAsync(int projectId, int userId, CancellationToken cancellationToken = default)
        => _context.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.UserId == userId && m.IsActive)
            .Select(m => (ProjectRole?)m.Role)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ProjectMemberReadModel>> GetMembersAsync(
        int projectId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query =
            from m in _context.ProjectMembers.AsNoTracking()
            join u in _context.Users.AsNoTracking() on m.UserId equals u.Id
            where m.ProjectId == projectId && (includeInactive || m.IsActive)
            orderby m.IsActive descending,
                    m.Role == ProjectRole.ProjectManager ? 0 : m.Role == ProjectRole.TeamLeader ? 1 : 2,
                    u.FullName
            select new { m.UserId, u.FullName, u.Email, m.Role, m.IsActive, m.JoinedAt, m.LeftAt };

        var rows = await query.ToListAsync(cancellationToken);

        return rows
            .Select(r => new ProjectMemberReadModel(r.UserId, r.FullName, r.Email, r.Role, r.IsActive, r.JoinedAt, r.LeftAt))
            .ToList();
    }

    public Task<ProjectMember?> GetActiveManagerAsync(int projectId, CancellationToken cancellationToken = default)
        => _context.ProjectMembers.FirstOrDefaultAsync(
            m => m.ProjectId == projectId && m.Role == ProjectRole.ProjectManager && m.IsActive, cancellationToken);

    public Task<int> CountActiveByRoleAsync(int projectId, ProjectRole role, CancellationToken cancellationToken = default)
        => _context.ProjectMembers.CountAsync(m => m.ProjectId == projectId && m.Role == role && m.IsActive, cancellationToken);

    public Task<bool> IsActiveMemberAsync(int projectId, int userId, CancellationToken cancellationToken = default)
        => _context.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId && m.IsActive, cancellationToken);

    public async Task<bool> AreAllActiveMembersAsync(
        int projectId,
        IReadOnlyCollection<int> userIds,
        ProjectRole? role = null,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return true;

        var query = _context.ProjectMembers
            .Where(m => m.ProjectId == projectId && m.IsActive && ids.Contains(m.UserId));

        if (role is { } requiredRole) query = query.Where(m => m.Role == requiredRole);

        return await query.CountAsync(cancellationToken) == ids.Count;
    }

    public async Task<IReadOnlyList<int>> GetActiveUserIdsByRoleAsync(
        int projectId, ProjectRole role, CancellationToken cancellationToken = default)
        => await _context.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.Role == role && m.IsActive)
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);

    public Task<bool> AnyForProjectAsync(int projectId, CancellationToken cancellationToken = default)
        => _context.ProjectMembers.AnyAsync(m => m.ProjectId == projectId, cancellationToken);

    public async Task AddAsync(ProjectMember member, CancellationToken cancellationToken = default)
        => await _context.ProjectMembers.AddAsync(member, cancellationToken);
}
