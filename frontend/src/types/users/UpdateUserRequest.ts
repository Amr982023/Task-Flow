export interface UpdateUserRequest {
  fullName: string
  phone: string | null
  rowVersion?: number
}
