import type { ProjectRole } from '@/types/enums/ProjectRole'

export interface TransferMemberRequest {
  targetProjectId: number
  role: ProjectRole
}
