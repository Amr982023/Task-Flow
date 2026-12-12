import type { TaskPriority } from '@/types/enums/TaskPriority'

export interface CreateTaskRequest {
  title: string
  description?: string | null
  priority?: TaskPriority
  dueDate?: string | null
  assigneeIds?: number[]
}
