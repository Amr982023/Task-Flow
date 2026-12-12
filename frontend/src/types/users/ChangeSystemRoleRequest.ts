import type { SystemRole } from '@/types/enums/SystemRole'

export interface ChangeSystemRoleRequest {
  systemRole: SystemRole
  rowVersion?: number
}
