import type { ProjectStatus } from '@/types/enums/ProjectStatus'

export interface ProjectQuery {
  search?: string
  status?: ProjectStatus
  pageNumber?: number
  pageSize?: number
}
