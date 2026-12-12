import type { AssignmentRejectionStatus } from '@/types/enums/AssignmentRejectionStatus'

export interface AssignmentRejection {
  id: number
  projectId: number
  taskId: number
  taskTitle: string
  userId: number
  userName: string
  reason: string
  status: AssignmentRejectionStatus
  createdAt: string
  handledBy: number | null
  handledAt: string | null
  rowVersion: number
}
