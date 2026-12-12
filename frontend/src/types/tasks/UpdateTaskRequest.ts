import type { TaskPriority } from '@/types/enums/TaskPriority'

export interface UpdateTaskRequest {
  title: string
  description?: string | null
  priority: TaskPriority
  dueDate?: string | null
  rowVersion?: number
}
