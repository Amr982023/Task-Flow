import type { ProjectRole } from '@/types/enums/ProjectRole'

export interface AddProjectMemberRequest {
  userId: number
  role: ProjectRole
}
