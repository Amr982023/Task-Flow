import type { SystemRole } from '@/types/enums/SystemRole'

export interface User {
  id: number
  fullName: string
  email: string
  phone: string | null
  systemRole: SystemRole
  isActive: boolean
  createdAt: string
  rowVersion: number
}
