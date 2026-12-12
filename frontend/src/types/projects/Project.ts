import type { ProjectRole } from '@/types/enums/ProjectRole'
import type { ProjectStatus } from '@/types/enums/ProjectStatus'

export interface Project {
  id: number
  name: string
  description: string | null
  startDate: string
  endDate: string | null
  status: ProjectStatus
  createdAt: string
  rowVersion: number
  myRole: ProjectRole | null
  hasProjectManager: boolean
}
