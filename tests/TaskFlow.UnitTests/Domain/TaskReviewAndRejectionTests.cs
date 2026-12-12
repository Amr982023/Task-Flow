using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.UnitTests.Domain;

public class TaskReviewAndRejectionTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Rejecting_a_review_requires_a_reason()
    {
        var result = TaskReview.Create(1, 2, 3, ReviewDecision.Rejected, "  ", Now);

        result.Error.Should().Be(ProjectTaskErrors.ReviewReasonRequired);
    }

    [Fact]
    public void Approving_does_not_need_a_reason()
    {
        TaskReview.Create(1, 2, 3, ReviewDecision.Approved, null, Now).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void An_employee_rejection_requires_a_reason()
    {
        TaskAssignmentRejection.Create(1, 2, 3, "", Now).Error.Should().Be(ProjectTaskErrors.RejectionReasonRequired);
    }

    [Fact]
    public void A_rejection_can_only_be_handled_once()
    {
        var rejection = TaskAssignmentRejection.Create(1, 2, 3, "too busy", Now).Value;

        rejection.MarkHandled(handledBy: 9, Now).IsSuccess.Should().BeTrue();
        rejection.Status.Should().Be(AssignmentRejectionStatus.Handled);

        rejection.MarkHandled(9, Now).Error.Should().Be(ProjectTaskErrors.RejectionAlreadyHandled);
    }

    [Fact]
    public void A_task_cannot_depend_on_itself()
    {
        TaskDependency.Create(1, predecessorTaskId: 5, dependentTaskId: 5).Error
            .Should().Be(ProjectTaskErrors.SelfDependency);
    }

    [Fact]
    public void Extension_request_must_move_the_end_date_forward()
    {
        var current = new DateOnly(2026, 6, 1);

        ProjectExtensionRequest.Create(1, 2, current.AddDays(-1), "need more time", current, Now).IsFailure.Should().BeTrue();

        var created = ProjectExtensionRequest.Create(1, 2, current.AddDays(10), "need more time", current, Now);
        created.IsSuccess.Should().BeTrue();
        created.Value.Status.Should().Be(ExtensionRequestStatus.Pending);
    }

    [Fact]
    public void An_extension_request_is_decided_only_once()
    {
        var request = ProjectExtensionRequest.Create(1, 2, new DateOnly(2026, 7, 1), "reason", null, Now).Value;

        request.Approve(decidedBy: 1, null, Now).IsSuccess.Should().BeTrue();
        request.Reject(1, "changed my mind", Now).Error.Should().Be(ProjectErrors.ExtensionAlreadyDecided);
    }
}
