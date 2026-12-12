import type { ProjectRole } from '@/types/enums/ProjectRole'

/** What the current user may do in a project. The API enforces the same rules; this only hides buttons that would fail. */
export interface ProjectPermissions {
  canManageMembers: boolean
  canManageTasks: boolean
  canSeeReports: boolean
  canReview: boolean
  canCompleteProject: boolean
  isEmployee: boolean
}

export function getProjectPermissions(isAdmin: boolean, role: ProjectRole | null | undefined): ProjectPermissions {
  const isPm = role === 'ProjectManager'
  const isTl = role === 'TeamLeader'

  return {
    canManageMembers: isAdmin || isPm,
    canManageTasks: isAdmin || isPm || isTl,
    canSeeReports: isAdmin || isPm || isTl,
    canReview: isTl, // only Team Leaders review, not even Admin
    canCompleteProject: isAdmin || isPm,
    isEmployee: role === 'Employee',
  }
}
