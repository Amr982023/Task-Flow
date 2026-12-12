import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

export interface TaskHistoryItem {
  id: number
  changedBy: number
  changedByName: string
  oldStatus: ProjectTaskStatus | null
  newStatus: ProjectTaskStatus
  reason: string | null
  changedAt: string
}
