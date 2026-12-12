import type { Assignee } from '@/types/tasks/Assignee'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { TaskPriority } from '@/types/enums/TaskPriority'

export interface TaskListItem {
  id: number
  projectId: number
  projectName: string
  title: string
  priority: TaskPriority
  status: ProjectTaskStatus
  dueDate: string | null
  isOverdue: boolean
  createdBy: number
  createdAt: string
  assignees: Assignee[]
}
