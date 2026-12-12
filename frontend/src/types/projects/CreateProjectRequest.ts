export interface CreateProjectRequest {
  name: string
  description?: string | null
  startDate: string
  endDate?: string | null
  projectManagerId?: number | null
}
