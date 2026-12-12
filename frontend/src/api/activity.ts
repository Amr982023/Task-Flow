import { api } from '@/api/client'
import type { PagedResult } from '@/types/common/PagedResult'
import type { ActivityLog } from '@/types/activity/ActivityLog'
import type { ActivityLogQuery } from '@/types/activity/ActivityLogQuery'

export const activityApi = {
  search: (params: ActivityLogQuery) => api.get<PagedResult<ActivityLog>>('/api/activity-logs', { params }).then((r) => r.data),
}
