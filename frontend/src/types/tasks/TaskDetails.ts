import type { Assignee } from '@/types/tasks/Assignee'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { TaskPriority } from '@/types/enums/TaskPriority'
import type { TaskRelated } from '@/types/tasks/TaskRelated'

export interface TaskDetails {
  id: number
  projectId: number
  projectName: string
  title: string
  description: string | null
  priority: TaskPriority
  status: ProjectTaskStatus
  dueDate: string | null
  isOverdue: boolean
  completedAt: string | null
  createdBy: number
  createdByName: string
  createdAt: string
  updatedAt: string
  rowVersion: number
  assignees: Assignee[]
  predecessors: TaskRelated[]
  dependents: TaskRelated[]
}
