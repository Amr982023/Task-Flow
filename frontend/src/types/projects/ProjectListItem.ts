import type { ProjectStatus } from '@/types/enums/ProjectStatus'

export interface ProjectListItem {
  id: number
  name: string
  status: ProjectStatus
  startDate: string
  endDate: string | null
  projectManagerName: string | null
  activeMemberCount: number
  taskCount: number
}
