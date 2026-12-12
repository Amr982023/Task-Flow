import { api } from '@/api/client'
import type { AuthResponse } from '@/types/auth/AuthResponse'
import type { LoginRequest } from '@/types/auth/LoginRequest'
import type { ChangePasswordRequest } from '@/types/auth/ChangePasswordRequest'
import type { User } from '@/types/users/User'

export const authApi = {
  login: (body: LoginRequest) => api.post<AuthResponse>('/api/auth/login', body).then((r) => r.data),
  me: () => api.get<User>('/api/auth/me').then((r) => r.data),
  changePassword: (body: ChangePasswordRequest) => api.post('/api/auth/change-password', body).then((r) => r.data),
}
