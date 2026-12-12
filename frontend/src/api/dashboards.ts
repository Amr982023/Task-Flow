import { api } from '@/api/client'
import type { AdminDashboard } from '@/types/dashboards/AdminDashboard'
import type { ProjectDashboard } from '@/types/dashboards/ProjectDashboard'
import type { EmployeeDashboard } from '@/types/dashboards/EmployeeDashboard'
import type { ProjectProgress } from '@/types/dashboards/ProjectProgress'
import type { StatusCount } from '@/types/dashboards/StatusCount'
import type { PriorityCount } from '@/types/dashboards/PriorityCount'
import type { EmployeePerformance } from '@/types/dashboards/EmployeePerformance'
import type { ReportQuery } from '@/types/dashboards/ReportQuery'
import type { OverdueReportQuery } from '@/types/dashboards/OverdueReportQuery'
import type { PagedResult } from '@/types/common/PagedResult'
import type { TaskListItem } from '@/types/tasks/TaskListItem'

export const dashboardsApi = {
  admin: () => api.get<AdminDashboard>('/api/dashboard/admin').then((r) => r.data),
  project: (id: number) => api.get<ProjectDashboard>(`/api/dashboard/projects/${id}`).then((r) => r.data),
  mine: () => api.get<EmployeeDashboard>('/api/dashboard/me').then((r) => r.data),
}

export const reportsApi = {
  projectProgress: (params: ReportQuery) => api.get<ProjectProgress[]>('/api/reports/project-progress', { params }).then((r) => r.data),
  taskStatus: (params: ReportQuery) => api.get<StatusCount[]>('/api/reports/task-status', { params }).then((r) => r.data),
  overdueTasks: (params: OverdueReportQuery) =>
    api.get<PagedResult<TaskListItem>>('/api/reports/overdue-tasks', { params }).then((r) => r.data),
  employeeCompletion: (params: ReportQuery) =>
    api.get<EmployeePerformance[]>('/api/reports/employee-completion', { params }).then((r) => r.data),
  taskPriority: (params: ReportQuery) => api.get<PriorityCount[]>('/api/reports/task-priority', { params }).then((r) => r.data),
}
