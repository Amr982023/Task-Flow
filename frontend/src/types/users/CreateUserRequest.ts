import type { SystemRole } from '@/types/enums/SystemRole'

export interface CreateUserRequest {
  fullName: string
  email: string
  password: string
  systemRole?: SystemRole
  phone?: string | null
}
