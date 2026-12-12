import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { TaskPriority } from '@/types/enums/TaskPriority'

export interface TaskQuery {
  status?: ProjectTaskStatus
  priority?: TaskPriority
  overdue?: boolean
  search?: string
  assigneeId?: number
  pageNumber?: number
  pageSize?: number
}
