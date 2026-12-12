export interface ProjectProgress {
  projectId: number
  projectName: string
  totalTasks: number
  completedTasks: number
  cancelledTasks: number
  overdueTasks: number
  progressPercent: number
}
