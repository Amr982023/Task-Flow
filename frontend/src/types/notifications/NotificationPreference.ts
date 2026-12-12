import type { NotificationType } from '@/types/enums/NotificationType'

export interface NotificationPreference {
  type: NotificationType
  inAppEnabled: boolean
  emailEnabled: boolean
}
