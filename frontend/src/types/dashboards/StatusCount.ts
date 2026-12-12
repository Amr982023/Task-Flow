import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

export interface StatusCount {
  status: ProjectTaskStatus
  count: number
}
