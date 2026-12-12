export interface UpdateProjectRequest {
  name: string
  description?: string | null
  startDate: string
  endDate?: string | null
  rowVersion?: number
}
