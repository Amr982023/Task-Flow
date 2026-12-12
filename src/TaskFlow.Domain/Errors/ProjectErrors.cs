using TaskFlow.Domain.Common;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Errors;

public static class ProjectErrors
{
    public static readonly Error NotFound = Error.NotFound("Project.NotFound", "Project was not found.");
    public static readonly Error NameRequired = Error.Validation("Project.NameRequired", "Project name is required.");
    public static readonly Error NameTooLong = Error.Validation("Project.NameTooLong", "Project name must not exceed 150 characters.");
    public static readonly Error InvalidDates = Error.Validation("Project.InvalidDates", "End date cannot be earlier than start date.");
    public static readonly Error NotActive = Error.Conflict("Project.NotActive", "The project is not active.");
    public static readonly Error Archived = Error.Conflict("Project.Archived", "An archived project cannot be modified. Reactivate it first.");
    public static readonly Error HasMembersOrTasks = Error.Conflict("Project.HasMembersOrTasks", "A project with members or tasks cannot be deleted. Archive it instead.");
    public static readonly Error NoProjectManager = Error.Conflict("Project.NoProjectManager", "Tasks cannot be created until a Project Manager is assigned.");

    public static Error InvalidStatusTransition(ProjectStatus from, ProjectStatus to)
        => Error.Conflict("Project.InvalidStatusTransition", $"Cannot move a project from {from} to {to}.");

    // Extension requests
    public static readonly Error ExtensionNotFound = Error.NotFound("Project.ExtensionNotFound", "Extension request was not found.");
    public static readonly Error ExtensionReasonRequired = Error.Validation("Project.ExtensionReasonRequired", "A reason for the extension is required.");
    public static readonly Error ExtensionDateInvalid = Error.Validation("Project.ExtensionDateInvalid", "The proposed end date must be later than the current end date.");
    public static readonly Error ExtensionAlreadyPending = Error.Conflict("Project.ExtensionAlreadyPending", "There is already a pending extension request for this project.");
    public static readonly Error ExtensionAlreadyDecided = Error.Conflict("Project.ExtensionAlreadyDecided", "This extension request has already been decided.");
}
