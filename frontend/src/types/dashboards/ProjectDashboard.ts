import type { EmployeePerformance } from '@/types/dashboards/EmployeePerformance'
import type { PriorityCount } from '@/types/dashboards/PriorityCount'
import type { ProjectProgress } from '@/types/dashboards/ProjectProgress'
import type { ProjectStatus } from '@/types/enums/ProjectStatus'
import type { StatusCount } from '@/types/dashboards/StatusCount'
import type { TaskListItem } from '@/types/tasks/TaskListItem'

export interface ProjectDashboard {
  projectId: number
  projectName: string
  projectStatus: ProjectStatus
  progress: ProjectProgress
  statusCounts: StatusCount[]
  priorityCounts: PriorityCount[]
  overdueTasks: number
  teamPerformance: EmployeePerformance[]
  awaitingReview: TaskListItem[]
  approvedReviews: number
  rejectedReviews: number
}
