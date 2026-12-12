import type { User } from '@/types/users/User'

export interface AuthResponse {
  accessToken: string
  expiresAtUtc: string
  user: User
}
