import type { ActivityAction } from '@/types/enums/ActivityAction'

export interface ActivityLog {
  id: number
  actorUserId: number
  actorName: string
  projectId: number | null
  taskId: number | null
  action: ActivityAction
  details: string | null
  reason: string | null
  createdAt: string
}
