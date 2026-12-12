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

public sealed class ProjectExtensionService : ServiceBase, IProjectExtensionService
{
    private readonly IProjectAccessService _access;
    private readonly IActivityLogger _activityLogger;

    public ProjectExtensionService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        TimeProvider timeProvider,
        IProjectAccessService access,
        IActivityLogger activityLogger)
        : base(uow, currentUser, timeProvider)
    {
        _access = access;
        _activityLogger = activityLogger;
    }

    public async Task<Result<ExtensionRequestDto>> CreateAsync(
        int projectId, CreateExtensionRequest request, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;

        // Only the Project Manager of the project requests an extension (Admin edits the date directly).
        var ctx = context.Value;
        if (!ctx.IsProjectManager) return ProjectMemberErrors.InsufficientRole;
        if (!context.Value.IsActive) return ProjectErrors.NotActive;

        if (await Uow.ExtensionRequests.HasPendingAsync(projectId, cancellationToken))
            return ProjectErrors.ExtensionAlreadyPending;

        var project = await Uow.Projects.GetByIdAsync(projectId, cancellationToken);
        if (project is null) return ProjectErrors.NotFound;

        var created = ProjectExtensionRequest.Create(
            projectId, ctx.UserId, request.ProposedEndDate, request.Reason, project.EndDate, UtcNow);
        if (created.IsFailure) return created.Error;

        var extensionRequest = created.Value;

        var result = await Uow.ExecuteInTransactionAsync<Result<ExtensionRequestDto>>(async () =>
        {
            await Uow.ExtensionRequests.AddAsync(extensionRequest, cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken);

            await _activityLogger.LogAsync(ActivityAction.ExtensionRequested, projectId, null,
                new { requestId = extensionRequest.Id, proposedEndDate = request.ProposedEndDate },
                request.Reason, cancellationToken: cancellationToken);
            await Uow.SaveChangesAsync(cancellationToken);

            var requester = await Uow.Users.GetByIdAsync(ctx.UserId, cancellationToken);
            return extensionRequest.ToDto(requester?.FullName ?? "Unknown");
        }, cancellationToken);

        return result;
    }

    public async Task<Result<IReadOnlyList<ExtensionRequestDto>>> ListByProjectAsync(
        int projectId, CancellationToken cancellationToken = default)
    {
        var context = await _access.GetContextAsync(projectId, cancellationToken);
        if (context.IsFailure) return context.Error;
        if (!context.Value.CanViewProjectReports) return ProjectMemberErrors.InsufficientRole;

        var requests = await Uow.ExtensionRequests.GetByProjectAsync(projectId, cancellationToken);
        return Result.Success(await MapAsync(requests, cancellationToken));
    }

    public async Task<Result<PagedResult<ExtensionRequestDto>>> ListPendingAsync(
        PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var page = await Uow.ExtensionRequests.GetPendingAsync(pagination.PageNumber, pagination.PageSize, cancellationToken);
        var items = await MapAsync(page.Items, cancellationToken);
        return new PagedResult<ExtensionRequestDto>(items, pagination.PageNumber, pagination.PageSize, page.TotalCount);
    }

    public Task<Result<ExtensionRequestDto>> ApproveAsync(
        int requestId, DecideExtensionRequest request, CancellationToken cancellationToken = default)
        => DecideAsync(requestId, request, approve: true, cancellationToken);

    public Task<Result<ExtensionRequestDto>> RejectAsync(
        int requestId, DecideExtensionRequest request, CancellationToken cancellationToken = default)
        => DecideAsync(requestId, request, approve: false, cancellationToken);

    private async Task<Result<ExtensionRequestDto>> DecideAsync(
        int requestId, DecideExtensionRequest request, bool approve, CancellationToken cancellationToken)
    {
        var admin = RequireAdmin();
        if (admin.IsFailure) return admin.Error;

        var extensionRequest = await Uow.ExtensionRequests.GetByIdAsync(requestId, cancellationToken);
        if (extensionRequest is null) return ProjectErrors.ExtensionNotFound;

        if (request.RowVersion is { } rowVersion) Uow.SetExpectedRowVersion(extensionRequest, rowVersion);

        var adminId = CurrentUser.UserId!.Value;
        var now = UtcNow;

        if (approve)
        {
            var project = await Uow.Projects.GetByIdAsync(extensionRequest.ProjectId, cancellationToken);
            if (project is null) return ProjectErrors.NotFound;

            var extended = project.ExtendEndDate(extensionRequest.ProposedEndDate);
            if (extended.IsFailure) return extended.Error;

            var approved = extensionRequest.Approve(adminId, request.DecisionReason, now);
            if (approved.IsFailure) return approved.Error;
        }
        else
        {
            var rejected = extensionRequest.Reject(adminId, request.DecisionReason, now);
            if (rejected.IsFailure) return rejected.Error;
        }

        await _activityLogger.LogAsync(
            approve ? ActivityAction.ExtensionApproved : ActivityAction.ExtensionRejected,
            extensionRequest.ProjectId, null,
            new { requestId = extensionRequest.Id, proposedEndDate = extensionRequest.ProposedEndDate },
            request.DecisionReason, cancellationToken: cancellationToken);

        await Uow.SaveChangesAsync(cancellationToken);
        await _access.InvalidateAsync(extensionRequest.ProjectId, cancellationToken: cancellationToken);

        var mapped = await MapAsync(new[] { extensionRequest }, cancellationToken);
        return mapped[0];
    }

    private async Task<IReadOnlyList<ExtensionRequestDto>> MapAsync(
        IReadOnlyCollection<ProjectExtensionRequest> requests, CancellationToken cancellationToken)
    {
        var userIds = requests.Select(r => r.RequestedBy).Distinct().ToList();
        var names = (await Uow.Users.GetByIdsAsync(userIds, cancellationToken)).ToDictionary(u => u.Id, u => u.FullName);

        return requests
            .Select(r => r.ToDto(names.TryGetValue(r.RequestedBy, out var name) ? name : "Unknown"))
            .ToList();
    }
}
