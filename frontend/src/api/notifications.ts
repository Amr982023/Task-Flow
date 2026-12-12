import { api } from '@/api/client'
import type { PagedResult } from '@/types/common/PagedResult'
import type { AppNotification } from '@/types/notifications/AppNotification'
import type { NotificationQuery } from '@/types/notifications/NotificationQuery'
import type { NotificationPreference } from '@/types/notifications/NotificationPreference'
import type { UnreadCount } from '@/types/notifications/UnreadCount'

export const notificationsApi = {
  list: (params: NotificationQuery) => api.get<PagedResult<AppNotification>>('/api/notifications', { params }).then((r) => r.data),
  unreadCount: () => api.get<UnreadCount>('/api/notifications/unread-count').then((r) => r.data),
  markRead: (id: number) => api.post(`/api/notifications/${id}/read`).then((r) => r.data),
  markAllRead: () => api.post('/api/notifications/read-all').then((r) => r.data),
  preferences: () => api.get<NotificationPreference[]>('/api/notifications/preferences').then((r) => r.data),
  updatePreferences: (preferences: NotificationPreference[]) =>
    api.put<NotificationPreference[]>('/api/notifications/preferences', { preferences }).then((r) => r.data),
}
