import type { ActivityLog } from '@/types/activity/ActivityLog'
import type { ProjectProgress } from '@/types/dashboards/ProjectProgress'
import type { StatusCount } from '@/types/dashboards/StatusCount'

export interface AdminDashboard {
  totalProjects: number
  activeProjects: number
  archivedProjects: number
  completedProjects: number
  totalUsers: number
  activeUsers: number
  overdueTasks: number
  taskStatusCounts: StatusCount[]
  projectProgress: ProjectProgress[]
  recentActivity: ActivityLog[]
}
