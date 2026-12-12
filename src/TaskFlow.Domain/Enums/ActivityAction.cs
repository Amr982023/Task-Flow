namespace TaskFlow.Domain.Enums;

public enum ActivityAction
{
    ProjectCreated,
    ProjectUpdated,
    ProjectArchived,
    ProjectReactivated,
    ProjectCompleted,
    ProjectDeleted,
    ProjectManagerChanged,
    MemberAdded,
    MemberRemoved,
    MemberRoleChanged,
    MemberTransferred,
    ExtensionRequested,
    ExtensionApproved,
    ExtensionRejected,
    TaskDeleted,
    TaskCancelled,
    AssigneesChanged,
    TaskApproved,
    TaskRejected,
    AssignmentRejected,
    AssignmentRejectionHandled,
    UserCreated,
    UserUpdated,
    UserActivated,
    UserDeactivated
}
