import type { TaskHistoryItem } from '@/types/tasks/TaskHistoryItem'
import type { TaskReview } from '@/types/tasks/TaskReview'

export interface TaskHistory {
  statusHistory: TaskHistoryItem[]
  reviews: TaskReview[]
}
