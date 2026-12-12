import type { SystemRole } from '@/types/enums/SystemRole'

export interface UserQuery {
  search?: string
  isActive?: boolean
  systemRole?: SystemRole
  pageNumber?: number
  pageSize?: number
}
