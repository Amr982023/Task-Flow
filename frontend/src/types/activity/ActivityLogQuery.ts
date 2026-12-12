import type { ActivityAction } from '@/types/enums/ActivityAction'

export interface ActivityLogQuery {
  projectId?: number
  taskId?: number
  actorUserId?: number
  action?: ActivityAction
  from?: string
  to?: string
  pageNumber?: number
  pageSize?: number
}
