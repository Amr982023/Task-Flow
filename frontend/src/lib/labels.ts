import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { TaskPriority } from '@/types/enums/TaskPriority'
import type { ProjectRole } from '@/types/enums/ProjectRole'
import type { SystemRole } from '@/types/enums/SystemRole'
import type { ProjectStatus } from '@/types/enums/ProjectStatus'
import type { ExtensionRequestStatus } from '@/types/enums/ExtensionRequestStatus'
import type { NotificationType } from '@/types/enums/NotificationType'
import type { ActivityAction } from '@/types/enums/ActivityAction'

export const taskStatusLabel: Record<ProjectTaskStatus, string> = {
  Created: 'Created',
  Assigned: 'Assigned',
  InProgress: 'In progress',
  UnderReview: 'Under review',
  Completed: 'Completed',
  Cancelled: 'Cancelled',
}

/** The five steps of the normal lifecycle, in order (Cancelled is outside the track). */
export const lifecycleSteps: ProjectTaskStatus[] = ['Created', 'Assigned', 'InProgress', 'UnderReview', 'Completed']

export const taskStatusColor: Record<ProjectTaskStatus, string> = {
  Created: 'var(--color-st-created)',
  Assigned: 'var(--color-st-assigned)',
  InProgress: 'var(--color-st-progress)',
  UnderReview: 'var(--color-st-review)',
  Completed: 'var(--color-st-done)',
  Cancelled: 'var(--color-st-cancelled)',
}

export const priorityLabel: Record<TaskPriority, string> = {
  Low: 'Low',
  Medium: 'Medium',
  High: 'High',
  Critical: 'Critical',
}

export const projectRoleLabel: Record<ProjectRole, string> = {
  ProjectManager: 'Project Manager',
  TeamLeader: 'Team Leader',
  Employee: 'Employee',
}

export const systemRoleLabel: Record<SystemRole, string> = {
  Admin: 'Admin',
  StandardUser: 'Standard user',
}

export const projectStatusLabel: Record<ProjectStatus, string> = {
  Active: 'Active',
  Archived: 'Archived',
  Completed: 'Completed',
}

export const extensionStatusLabel: Record<ExtensionRequestStatus, string> = {
  Pending: 'Pending',
  Approved: 'Approved',
  Rejected: 'Rejected',
}

export const notificationTypeLabel: Record<NotificationType, string> = {
  TaskAssigned: 'A task is assigned to me',
  AssigneesChanged: 'A task I was on is reassigned',
  AssignmentRejected: 'An employee rejects a task assignment',
  TaskSubmittedForReview: 'A task is submitted for my review',
  TaskApproved: 'A task is approved',
  TaskRejected: 'A task is rejected',
  TaskCommented: 'Someone comments on a task',
  TaskDueSoon: 'A task is due soon',
  TaskOverdue: 'A task becomes overdue',
  ProjectMembershipChanged: 'My project membership changes',
  ProjectRoleChanged: 'My role in a project changes',
}

export const activityActionLabel: Record<ActivityAction, string> = {
  ProjectCreated: 'Project created',
  ProjectUpdated: 'Project updated',
  ProjectArchived: 'Project archived',
  ProjectReactivated: 'Project reactivated',
  ProjectCompleted: 'Project completed',
  ProjectDeleted: 'Project deleted',
  ProjectManagerChanged: 'Project Manager changed',
  MemberAdded: 'Member added',
  MemberRemoved: 'Member removed',
  MemberRoleChanged: 'Member role changed',
  MemberTransferred: 'Member transferred',
  ExtensionRequested: 'Extension requested',
  ExtensionApproved: 'Extension approved',
  ExtensionRejected: 'Extension rejected',
  TaskDeleted: 'Task deleted',
  TaskCancelled: 'Task cancelled',
  AssigneesChanged: 'Assignees changed',
  TaskApproved: 'Task approved',
  TaskRejected: 'Task rejected',
  AssignmentRejected: 'Assignment rejected',
  AssignmentRejectionHandled: 'Assignment rejection handled',
  UserCreated: 'User created',
  UserUpdated: 'User updated',
  UserActivated: 'User activated',
  UserDeactivated: 'User deactivated',
}

export const allTaskStatuses = Object.keys(taskStatusLabel) as ProjectTaskStatus[]
export const allPriorities = Object.keys(priorityLabel) as TaskPriority[]
export const allProjectRoles = Object.keys(projectRoleLabel) as ProjectRole[]
export const allNotificationTypes = Object.keys(notificationTypeLabel) as NotificationType[]
export const allActivityActions = Object.keys(activityActionLabel) as ActivityAction[]
