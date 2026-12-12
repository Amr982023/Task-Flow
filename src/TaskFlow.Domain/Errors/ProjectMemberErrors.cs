using TaskFlow.Domain.Common;

namespace TaskFlow.Domain.Errors;

public static class ProjectMemberErrors
{
    public static readonly Error NotFound = Error.NotFound("Member.NotFound", "Project member was not found.");
    public static readonly Error NotAMember = Error.Forbidden("Member.NotAMember", "You are not a member of this project.");
    public static readonly Error AlreadyMember = Error.Conflict("Member.AlreadyMember", "The user is already a member of this project.");
    public static readonly Error NotActive = Error.Conflict("Member.NotActive", "The member is no longer active in this project.");
    public static readonly Error AlreadyActive = Error.Conflict("Member.AlreadyActive", "The member is already active in this project.");
    public static readonly Error InvalidRole = Error.Validation("Member.InvalidRole", "The project role is invalid.");
    public static readonly Error ManagerAlreadyExists = Error.Conflict("Member.ManagerAlreadyExists", "The project already has a Project Manager.");
    public static readonly Error CannotRemoveSelfAsManager = Error.Forbidden("Member.CannotRemoveSelfAsManager", "A Project Manager cannot remove themselves from their project.");
    public static readonly Error HasOpenTasks = Error.Conflict("Member.HasOpenTasks", "Open tasks assigned to this member must be reassigned first.");
    public static readonly Error InsufficientRole = Error.Forbidden("Member.InsufficientRole", "Your project role does not allow this action.");
}
