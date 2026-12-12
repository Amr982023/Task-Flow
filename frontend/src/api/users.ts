import { api, idempotencyHeader } from '@/api/client'
import type { PagedResult } from '@/types/common/PagedResult'
import type { User } from '@/types/users/User'
import type { UserSummary } from '@/types/users/UserSummary'
import type { UserQuery } from '@/types/users/UserQuery'
import type { CreateUserRequest } from '@/types/users/CreateUserRequest'
import type { UpdateUserRequest } from '@/types/users/UpdateUserRequest'
import type { ChangeSystemRoleRequest } from '@/types/users/ChangeSystemRoleRequest'
import type { SetUserActiveRequest } from '@/types/users/SetUserActiveRequest'

export const usersApi = {
  search: (params: UserQuery) => api.get<PagedResult<User>>('/api/users', { params }).then((r) => r.data),
  lookup: (search: string) => api.get<UserSummary[]>('/api/users/lookup', { params: { search } }).then((r) => r.data),
  create: (body: CreateUserRequest, key?: string) => api.post<User>('/api/users', body, idempotencyHeader(key)).then((r) => r.data),
  update: (id: number, body: UpdateUserRequest) => api.put<User>(`/api/users/${id}`, body).then((r) => r.data),
  changeSystemRole: (id: number, body: ChangeSystemRoleRequest) =>
    api.put<User>(`/api/users/${id}/system-role`, body).then((r) => r.data),
  setActive: (id: number, body: SetUserActiveRequest) => api.put<User>(`/api/users/${id}/active`, body).then((r) => r.data),
}
