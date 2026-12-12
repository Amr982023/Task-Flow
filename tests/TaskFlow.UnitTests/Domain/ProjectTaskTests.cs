using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Errors;

namespace TaskFlow.UnitTests.Domain;

public class ProjectTaskTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static ProjectTask NewTask(DateTime? dueDate = null)
        => ProjectTask.Create(1, "Write report", null, TaskPriority.Medium, dueDate, createdBy: 7, Now).Value;

    /// <summary>Walks a task to the requested status through the real transitions.</summary>
    private static ProjectTask TaskIn(ProjectTaskStatus status)
    {
        var task = NewTask();
        if (status == ProjectTaskStatus.Created) return task;

        task.OnAssigned(Now);
        if (status == ProjectTaskStatus.Assigned) return task;

        task.Start(Now);
        if (status == ProjectTaskStatus.InProgress) return task;

        task.SubmitForReview(Now);
        if (status == ProjectTaskStatus.UnderReview) return task;

        if (status == ProjectTaskStatus.Completed) task.Approve(Now);
        if (status == ProjectTaskStatus.Cancelled) return CancelledTask();
        return task;
    }

    private static ProjectTask CancelledTask()
    {
        var task = NewTask();
        task.Cancel("not needed", Now);
        return task;
    }

    [Fact]
    public void Create_starts_in_Created_status()
    {
        var task = NewTask();

        task.Status.Should().Be(ProjectTaskStatus.Created);
        task.Title.Should().Be("Write report");
        task.IsDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_an_empty_title(string title)
    {
        var result = ProjectTask.Create(1, title, null, TaskPriority.Low, null, 7, Now);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProjectTaskErrors.TitleRequired);
    }

    [Fact]
    public void Create_rejects_a_title_longer_than_200_characters()
    {
        var result = ProjectTask.Create(1, new string('a', 201), null, TaskPriority.Low, null, 7, Now);

        result.Error.Should().Be(ProjectTaskErrors.TitleTooLong);
    }

    [Fact]
    public void Happy_path_walks_the_whole_lifecycle()
    {
        var task = NewTask();

        task.OnAssigned(Now).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.Assigned);

        task.Start(Now).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.InProgress);

        task.SubmitForReview(Now).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.UnderReview);

        task.Approve(Now.AddHours(1)).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.Completed);
        task.CompletedAt.Should().Be(Now.AddHours(1));
    }

    [Fact]
    public void Rejecting_a_submitted_task_sends_it_back_to_InProgress()
    {
        var task = TaskIn(ProjectTaskStatus.UnderReview);

        task.Reject(Now).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(ProjectTaskStatus.InProgress);
    }

    [Fact]
    public void Starting_twice_is_a_no_op_because_another_assignee_may_have_started_it()
    {
        var task = TaskIn(ProjectTaskStatus.InProgress);

        task.Start(Now).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(ProjectTaskStatus.InProgress);
    }

    [Fact]
    public void Cannot_start_a_task_that_was_never_assigned()
    {
        var task = NewTask();

        var result = task.Start(Now);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.InvalidTransition");
    }

    [Fact]
    public void Cannot_submit_a_task_that_is_not_in_progress()
    {
        var task = TaskIn(ProjectTaskStatus.Assigned);

        task.SubmitForReview(Now).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Cannot_approve_a_task_that_is_not_under_review()
    {
        var task = TaskIn(ProjectTaskStatus.InProgress);

        task.Approve(Now).IsFailure.Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.InProgress);
    }

    [Fact]
    public void A_completed_task_is_immutable()
    {
        var task = TaskIn(ProjectTaskStatus.Completed);

        task.UpdateDetails("New title", null, TaskPriority.High, null, Now).Error
            .Should().Be(ProjectTaskErrors.CompletedTaskImmutable);
        task.OnAssigned(Now).IsFailure.Should().BeTrue();
        task.Cancel("because", Now).IsFailure.Should().BeTrue();
        task.Reject(Now).IsFailure.Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.Completed);
    }

    [Fact]
    public void A_completed_task_cannot_be_deleted()
    {
        var task = TaskIn(ProjectTaskStatus.Completed);

        task.SoftDelete(deletedBy: 1, "cleanup", Now).IsFailure.Should().BeTrue();
        task.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Cancel_requires_a_reason()
    {
        var task = NewTask();

        task.Cancel("  ", Now).Error.Should().Be(ProjectTaskErrors.ReasonRequired);
        task.Status.Should().Be(ProjectTaskStatus.Created);
    }

    [Fact]
    public void Cancel_moves_an_open_task_to_Cancelled()
    {
        var task = TaskIn(ProjectTaskStatus.InProgress);

        task.Cancel("scope changed", Now).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(ProjectTaskStatus.Cancelled);
    }

    [Fact]
    public void SoftDelete_records_who_when_and_why()
    {
        var task = NewTask();

        task.SoftDelete(deletedBy: 9, "duplicate", Now).IsSuccess.Should().BeTrue();

        task.IsDeleted.Should().BeTrue();
        task.DeletedBy.Should().Be(9);
        task.DeletedAt.Should().Be(Now);
        task.DeletionReason.Should().Be("duplicate");
    }

    [Fact]
    public void SoftDelete_requires_a_reason()
    {
        NewTask().SoftDelete(9, "", Now).Error.Should().Be(ProjectTaskErrors.ReasonRequired);
    }

    [Fact]
    public void Overdue_is_an_indicator_and_never_changes_the_status()
    {
        var task = NewTask(dueDate: Now.AddDays(1));
        var later = Now.AddDays(3);

        task.IsOverdue(later).Should().BeTrue();
        task.Status.Should().Be(ProjectTaskStatus.Created);
        task.IsOverdue(Now).Should().BeFalse();
    }

    [Fact]
    public void An_overdue_task_can_still_be_started_and_submitted()
    {
        var task = NewTask(dueDate: Now.AddDays(-1));
        task.OnAssigned(Now);

        task.Start(Now).IsSuccess.Should().BeTrue();
        task.SubmitForReview(Now).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void A_finished_task_is_never_overdue()
    {
        var task = TaskIn(ProjectTaskStatus.Completed);

        task.IsOverdue(Now.AddYears(1)).Should().BeFalse();
    }

    [Fact]
    public void Changing_the_due_date_resets_the_reminder_flags()
    {
        var task = NewTask(dueDate: Now.AddDays(1));
        task.MarkDueSoonNotified(Now);
        task.MarkOverdueNotified(Now);

        task.UpdateDetails("Write report", null, TaskPriority.Medium, Now.AddDays(5), Now);

        task.DueSoonNotifiedAt.Should().BeNull();
        task.OverdueNotifiedAt.Should().BeNull();
    }

    [Fact]
    public void Keeping_the_same_due_date_keeps_the_reminder_flags()
    {
        var due = Now.AddDays(1);
        var task = NewTask(dueDate: due);
        task.MarkDueSoonNotified(Now);

        task.UpdateDetails("Renamed", null, TaskPriority.High, due, Now);

        task.DueSoonNotifiedAt.Should().Be(Now);
    }
}
