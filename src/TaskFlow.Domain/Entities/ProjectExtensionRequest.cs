using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.Domain.Entities;

/// <summary>A Project Manager's request to extend the project end date. Admin approves or rejects it.</summary>
public class ProjectExtensionRequest : BaseEntity, IVersioned
{
    private ProjectExtensionRequest() { }

    public int ProjectId { get; private set; }
    public int RequestedBy { get; private set; }
    public DateOnly ProposedEndDate { get; private set; }
    public string Reason { get; private set; } = null!;
    public ExtensionRequestStatus Status { get; private set; }
    public int? DecidedBy { get; private set; }
    public string? DecisionReason { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public uint RowVersion { get; private set; }

    public static Result<ProjectExtensionRequest> Create(
        int projectId,
        int requestedBy,
        DateOnly proposedEndDate,
        string reason,
        DateOnly? currentEndDate,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ProjectErrors.ExtensionReasonRequired;

        if (currentEndDate.HasValue && proposedEndDate <= currentEndDate.Value)
            return ProjectErrors.ExtensionDateInvalid;

        return new ProjectExtensionRequest
        {
            ProjectId = projectId,
            RequestedBy = requestedBy,
            ProposedEndDate = proposedEndDate,
            Reason = reason.Trim(),
            Status = ExtensionRequestStatus.Pending,
            RequestedAt = utcNow
        };
    }

    public Result Approve(int decidedBy, string? decisionReason, DateTime utcNow)
        => Decide(ExtensionRequestStatus.Approved, decidedBy, decisionReason, utcNow);

    public Result Reject(int decidedBy, string? decisionReason, DateTime utcNow)
        => Decide(ExtensionRequestStatus.Rejected, decidedBy, decisionReason, utcNow);

    private Result Decide(ExtensionRequestStatus decision, int decidedBy, string? decisionReason, DateTime utcNow)
    {
        if (Status != ExtensionRequestStatus.Pending)
            return Result.Failure(ProjectErrors.ExtensionAlreadyDecided);

        Status = decision;
        DecidedBy = decidedBy;
        DecisionReason = TextNormalizer.Optional(decisionReason);
        DecidedAt = utcNow;
        return Result.Success();
    }
}
