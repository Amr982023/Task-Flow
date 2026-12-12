import type { NotificationType } from '@/types/enums/NotificationType'

export interface AppNotification {
  id: number
  projectId: number | null
  taskId: number | null
  type: NotificationType
  title: string
  message: string
  isRead: boolean
  createdAt: string
}
