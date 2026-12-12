using TaskFlow.Application.Common;
using TaskFlow.Application.DTOs.Projects;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Mapping;
using TaskFlow.Domain.Common;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;
using TaskFlow.Domain.Interfaces;

namespace TaskFlow.Application.Services;

public sealed class ProjectMemberService : ServiceBase, IProjectMemberService
{
    private readonly IProjectAccessService _access;
    private readonly IActivityLogger _activityLogger;
    private readonly INotificationPublisher _notifications;

    public ProjectMemberService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        IActivityLogger activityLogger,
        INotificationPublisher notifications)
        : base(uow, currentUser, timeProvider)
    {
        _access = access;
        _activityLogger = activityLogger;
        _notifications = notifications;
    }

    public async Task<Result<IReadOnlyList<ProjectMemberDto>>> GetMembersAsync(
        int projectId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        // Only managers see the members who already left.
        var withInactive = includeInactive && context.Value.CanManageMembers;
        var members = await Uow.ProjectMembers.GetMembersAsync(projectId, withInactive, cancellationToken);
        return members.Select(m => m.ToDto()).ToList();
    }

    public async Task<Result<ProjectMemberDto>> AddAsync(
        int projectId, AddProjectMemberRequest request, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        var ctx = context.Value;
        if (!ctx.CanManageMembers) return ProjectMemberErrors.InsufficientRole;
        if (ctx.Status == ProjectStatus.Archived) return ProjectErrors.Archived;
        if (!Enum.IsDefined(request.Role)) return ProjectMemberErrors.InvalidRole;

        // Only Admin appoints a Project Manager, and only when the seat is empty (otherwise use "replace manager").
        if (request.Role == ProjectRole.ProjectManager)
        {
            if (!ctx.IsAdmin) return ProjectMemberErrors.InsufficientRole;
            if (await Uow.ProjectMembers.GetActiveManagerAsync(projectId, cancellationToken) is not null)
                return ProjectMemberErrors.ManagerAlreadyExists;
        }

        var user = await Uow.Users.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null) return UserErrors.NotFound;
        if (!user.IsActive) return UserErrors.Inactive;

        var now = UtcNow;
        var member = await Uow.ProjectMembers.GetAsync(projectId, user.Id, cancellationToken);

        if (member is null)
        {
            member = ProjectMember.Create(projectId, user.Id, request.Role, now);
            await Uow.ProjectMembers.AddAsync(member, cancellationToken);
        }
        else
        {
            if (member.IsActive) return ProjectMemberErrors.AlreadyMember;

            // A member who left before is re-added by reusing the same row, so history stays attached.
            var rejoined = member.Rejoin(request.Role, now);
            if (rejoined.IsFailure) return rejoined.Error;
        }

        await _activityLogger.LogAsync(ActivityAction.MemberAdded, projectId, null,
            new { userId = user.Id, role = request.Role }, cancellationToken: cancellationToken);

        await _notifications.PublishAsync(
            new[] { user.Id },
            NotificationType.ProjectMembershipChanged,
            "Added to a project",
            $"You were added to \"{ctx.Name}\" as {request.Role}.",
            projectId, null, ctx.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(projectId, user.Id, cancellationToken);

        return member.ToDto(user);
    }

    public async Task<Result<ProjectMemberDto>> ChangeRoleAsync(
        int projectId, int userId, ChangeMemberRoleRequest request, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        var ctx = context.Value;
        if (!ctx.CanManageMembers) return ProjectMemberErrors.InsufficientRole;
        if (ctx.Status == ProjectStatus.Archived) return ProjectErrors.Archived;

        var member = await Uow.ProjectMembers.GetAsync(projectId, userId, cancellationToken);
        if (member is null) return ProjectMemberErrors.NotFound;
        if (!member.IsActive) return ProjectMemberErrors.NotActive;

        // The Project Manager seat is managed by Admin only (appoint / replace / demote).
        if ((member.Role == ProjectRole.ProjectManager || request.Role == ProjectRole.ProjectManager) && !ctx.IsAdmin)
            return ProjectMemberErrors.InsufficientRole;

        if (request.Role == ProjectRole.ProjectManager && member.Role != ProjectRole.ProjectManager
            && await Uow.ProjectMembers.GetActiveManagerAsync(projectId, cancellationToken) is not null)
            return ProjectMemberErrors.ManagerAlreadyExists;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(member, rowVersion);

        var oldRole = member.Role;
        var changed = member.ChangeRole(request.Role);
        if (changed.IsFailure) return changed.Error;

        var user = await Uow.Users.GetByIdAsync(userId, cancellationToken);
        if (user is null) return UserErrors.NotFound;

        await _activityLogger.LogAsync(ActivityAction.MemberRoleChanged, projectId, null,
            new { userId, oldRole, newRole = request.Role }, cancellationToken: cancellationToken);

        await _notifications.PublishAsync(
            new[] { userId },
            NotificationType.ProjectRoleChanged,
            "Your project role changed",
            $"Your role in \"{ctx.Name}\" changed from {oldRole} to {request.Role}.",
            projectId, null, ctx.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(projectId, userId, cancellationToken);

        return member.ToDto(user);
    }

    public async Task<Result> RemoveAsync(int projectId, int userId, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return Result.Failure(context.Error);

        var ctx = context.Value;
        if (!ctx.CanManageMembers) return Result.Failure(ProjectMemberErrors.InsufficientRole);

        var member = await Uow.ProjectMembers.GetAsync(projectId, userId, cancellationToken);
        if (member is null) return Result.Failure(ProjectMemberErrors.NotFound);
        if (!member.IsActive) return Result.Failure(ProjectMemberErrors.NotActive);

        if (member.Role == ProjectRole.ProjectManager)
        {
            if (ctx.UserId == userId && !ctx.IsAdmin)
                return Result.Failure(ProjectMemberErrors.CannotRemoveSelfAsManager);

            if (!ctx.IsAdmin) return Result.Failure(ProjectMemberErrors.InsufficientRole);
        }

        // Open tasks must be reassigned before the member can leave the ctx.
        if (await Uow.TaskAssignees.CountOpenTasksAssignedToAsync(projectId, userId, cancellationToken) > 0)
            return Result.Failure(ProjectMemberErrors.HasOpenTasks);

        var removed = member.Remove(UtcNow);
        if (removed.IsFailure) return removed;

        await _activityLogger.LogAsync(ActivityAction.MemberRemoved, projectId, null,
            new { userId, role = member.Role }, cancellationToken: cancellationToken);

        await _notifications.PublishAsync(
            new[] { userId },
            NotificationType.ProjectMembershipChanged,
            "Removed from a project",
            $"You were removed from \"{ctx.Name}\".",
            projectId, null, ctx.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(projectId, userId, cancellationToken);

        return Result.Success();
    }

    public async Task<Result<ProjectMemberDto>> ReplaceManagerAsync(
        int projectId, ReplaceProjectManagerRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        var ctx = context.Value;
        if (ctx.Status == ProjectStatus.Archived) return ProjectErrors.Archived;

        // The replacement must already be a registered, active user.
        var newManager = await Uow.Users.GetByIdAsync(request.UserId, cancellationToken);
        if (newManager is null) return UserErrors.NotFound;
        if (!newManager.IsActive) return UserErrors.Inactive;

        var actorId = context.Value.UserId;
        var now = UtcNow;

        var result = await Uow.ExecuteInTransactionAsync<Result<ProjectMemberDto>>(async () =>
        {
            var current = await Uow.ProjectMembers.GetActiveManagerAsync(projectId, cancellationToken);

            if (current is not null && current.UserId == newManager.Id)
                return current.ToDto(newManager); // already the Project Manager: nothing to do

            // Step 1: the previous manager leaves the project automatically.
            // It is saved first because the database allows only one active manager per ctx.
            if (current is not null)
            {
                var removed = current.Remove(now);
                if (removed.IsFailure) return removed.Error;
                await Uow.SaveChangesAsync(cancellationToken);
            }

            // Step 2: the new manager takes the seat (new row, existing member, or a member who left before).
            var member = await Uow.ProjectMembers.GetAsync(projectId, newManager.Id, cancellationToken);
            if (member is null)
            {
                member = ProjectMember.Create(projectId, newManager.Id, ProjectRole.ProjectManager, now);
                await Uow.ProjectMembers.AddAsync(member, cancellationToken);
            }
            else
            {
                var changed = member.IsActive
                    ? member.ChangeRole(ProjectRole.ProjectManager)
                    : member.Rejoin(ProjectRole.ProjectManager, now);
                if (changed.IsFailure) return changed.Error;
            }

            await _activityLogger.LogAsync(ActivityAction.ProjectManagerChanged, projectId, null,
                new { previousManagerId = current?.UserId, newManagerId = newManager.Id }, cancellationToken: cancellationToken);

            await _notifications.PublishAsync(
                new[] { newManager.Id },
                NotificationType.ProjectRoleChanged,
                "You are the Project Manager",
                $"You were assigned as Project Manager of \"{ctx.Name}\".",
                projectId, null, actorId, cancellationToken);

            if (current is not null)
                await _notifications.PublishAsync(
                    new[] { current.UserId },
                    NotificationType.ProjectMembershipChanged,
                    "Replaced as Project Manager",
                    $"You were replaced as Project Manager of \"{ctx.Name}\" and removed from the ctx.",
                    projectId, null, actorId, cancellationToken);

            await Uow.SaveChangesAsync(cancellationToken);
            return member.ToDto(newManager);
        }, cancellationToken);

        if (result.IsSuccess)
        {
            await _access.InvalidateAsync(projectId, newManager.Id, cancellationToken);
            await _access.InvalidateAsync(projectId, cancellationToken: cancellationToken);
        }

        return result;
    }

    public async Task<Result<ProjectMemberDto>> TransferAsync(
        int sourceProjectId, int userId, TransferMemberRequest request, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        if (request.TargetProjectId == sourceProjectId) return ProjectMemberErrors.AlreadyMember;
        if (!Enum.IsDefined(request.Role)) return ProjectMemberErrors.InvalidRole;

        var sourceContext = await _access.GetContextAsync(sourceProjectId, cancellationToken);
        if (sourceContext.IsFailure) return sourceContext.Error;

        var targetContext = await _access.GetContextAsync(request.TargetProjectId, cancellationToken);
        if (targetContext.IsFailure) return targetContext.Error;

        var source = sourceContext.Value;
        var target = targetContext.Value;
        if (target.Status == ProjectStatus.Archived) return ProjectErrors.Archived;

        var sourceMember = await Uow.ProjectMembers.GetAsync(sourceProjectId, userId, cancellationToken);
        if (sourceMember is null || !sourceMember.IsActive) return ProjectMemberErrors.NotFound;

        // Open tasks assigned to the user must be reassigned before the transfer is completed.
        if (await Uow.TaskAssignees.CountOpenTasksAssignedToAsync(sourceProjectId, userId, cancellationToken) > 0)
            return ProjectMemberErrors.HasOpenTasks;

        if (request.Role == ProjectRole.ProjectManager
            && await Uow.ProjectMembers.GetActiveManagerAsync(request.TargetProjectId, cancellationToken) is not null)
            return ProjectMemberErrors.ManagerAlreadyExists;

        var user = await Uow.Users.GetByIdAsync(userId, cancellationToken);
        if (user is null) return UserErrors.NotFound;

        var now = UtcNow;
        var targetMember = await Uow.ProjectMembers.GetAsync(request.TargetProjectId, userId, cancellationToken);

        if (targetMember is null)
        {
            targetMember = ProjectMember.Create(request.TargetProjectId, userId, request.Role, now);
            await Uow.ProjectMembers.AddAsync(targetMember, cancellationToken);
        }
        else
        {
            if (targetMember.IsActive) return ProjectMemberErrors.AlreadyMember;
            var rejoined = targetMember.Rejoin(request.Role, now);
            if (rejoined.IsFailure) return rejoined.Error;
        }

        var removed = sourceMember.Remove(now);
        if (removed.IsFailure) return removed.Error;

        // Existing tasks, comments and history stay in the original project.
        await _activityLogger.LogAsync(ActivityAction.MemberTransferred, sourceProjectId, null,
            new { userId, direction = "out", toProjectId = request.TargetProjectId }, cancellationToken: cancellationToken);
        await _activityLogger.LogAsync(ActivityAction.MemberTransferred, request.TargetProjectId, null,
            new { userId, direction = "in", fromProjectId = sourceProjectId, role = request.Role }, cancellationToken: cancellationToken);

        await _notifications.PublishAsync(
            new[] { userId },
            NotificationType.ProjectMembershipChanged,
            "Moved to another project",
            $"You were moved from \"{source.Name}\" to \"{target.Name}\" as {request.Role}.",
            request.TargetProjectId, null, CurrentUser.UserId, cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);

        await _access.InvalidateAsync(sourceProjectId, userId, cancellationToken);
        await _access.InvalidateAsync(request.TargetProjectId, userId, cancellationToken);

        return targetMember.ToDto(user);
    }
}
