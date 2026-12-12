import type { PriorityCount } from '@/types/dashboards/PriorityCount'
import type { StatusCount } from '@/types/dashboards/StatusCount'
import type { TaskListItem } from '@/types/tasks/TaskListItem'

export interface EmployeeDashboard {
  statusCounts: StatusCount[]
  priorityCounts: PriorityCount[]
  overdueTasks: number
  upcomingTasks: TaskListItem[]
  unreadNotifications: number
}
