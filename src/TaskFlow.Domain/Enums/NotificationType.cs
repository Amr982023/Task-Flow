namespace TaskFlow.Domain.Enums;

public enum NotificationType
{
    TaskAssigned,
    AssigneesChanged,
    AssignmentRejected,
    TaskSubmittedForReview,
    TaskApproved,
    TaskRejected,
    TaskCommented,
    TaskDueSoon,
    TaskOverdue,
    ProjectMembershipChanged,
    ProjectRoleChanged
}
