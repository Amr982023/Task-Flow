import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

export interface TaskRelated {
  taskId: number
  title: string
  status: ProjectTaskStatus
}
