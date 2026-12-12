import type { NotificationPreference } from '@/types/notifications/NotificationPreference'

export interface UpdateNotificationPreferencesRequest {
  preferences: NotificationPreference[]
}
