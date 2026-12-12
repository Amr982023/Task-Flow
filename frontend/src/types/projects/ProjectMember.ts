import type { ProjectRole } from '@/types/enums/ProjectRole'

export interface ProjectMember {
  userId: number
  fullName: string
  email: string
  role: ProjectRole
  isActive: boolean
  joinedAt: string
  leftAt: string | null
}
