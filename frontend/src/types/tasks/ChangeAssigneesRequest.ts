export interface ChangeAssigneesRequest {
  userIds: number[]
  reason?: string | null
  rowVersion?: number
}
