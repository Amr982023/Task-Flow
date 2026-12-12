import { api, idempotencyHeader } from '@/api/client'
import type { PagedResult } from '@/types/common/PagedResult'
import type { Project } from '@/types/projects/Project'
import type { ProjectListItem } from '@/types/projects/ProjectListItem'
import type { ProjectQuery } from '@/types/projects/ProjectQuery'
import type { CreateProjectRequest } from '@/types/projects/CreateProjectRequest'
import type { UpdateProjectRequest } from '@/types/projects/UpdateProjectRequest'
import type { CompleteProjectRequest } from '@/types/projects/CompleteProjectRequest'
import type { ProjectMember } from '@/types/projects/ProjectMember'
import type { AddProjectMemberRequest } from '@/types/projects/AddProjectMemberRequest'
import type { ChangeMemberRoleRequest } from '@/types/projects/ChangeMemberRoleRequest'
import type { ReplaceProjectManagerRequest } from '@/types/projects/ReplaceProjectManagerRequest'
import type { TransferMemberRequest } from '@/types/projects/TransferMemberRequest'
import type { ExtensionRequest } from '@/types/projects/ExtensionRequest'
import type { CreateExtensionRequest } from '@/types/projects/CreateExtensionRequest'
import type { DecideExtensionRequest } from '@/types/projects/DecideExtensionRequest'

export const projectsApi = {
  list: (params: ProjectQuery) => api.get<PagedResult<ProjectListItem>>('/api/projects', { params }).then((r) => r.data),
  get: (id: number) => api.get<Project>(`/api/projects/${id}`).then((r) => r.data),
  create: (body: CreateProjectRequest, key?: string) =>
    api.post<Project>('/api/projects', body, idempotencyHeader(key)).then((r) => r.data),
  update: (id: number, body: UpdateProjectRequest) => api.put<Project>(`/api/projects/${id}`, body).then((r) => r.data),
  archive: (id: number, rowVersion?: number) => api.post<Project>(`/api/projects/${id}/archive`, { rowVersion }).then((r) => r.data),
  reactivate: (id: number, rowVersion?: number) => api.post<Project>(`/api/projects/${id}/reactivate`, { rowVersion }).then((r) => r.data),
  complete: (id: number, body: CompleteProjectRequest) => api.post<Project>(`/api/projects/${id}/complete`, body).then((r) => r.data),
  remove: (id: number) => api.delete(`/api/projects/${id}`).then((r) => r.data),

  members: (id: number, includeInactive = false) =>
    api.get<ProjectMember[]>(`/api/projects/${id}/members`, { params: { includeInactive } }).then((r) => r.data),
  addMember: (id: number, body: AddProjectMemberRequest, key?: string) =>
    api.post<ProjectMember>(`/api/projects/${id}/members`, body, idempotencyHeader(key)).then((r) => r.data),
  changeMemberRole: (id: number, userId: number, body: ChangeMemberRoleRequest) =>
    api.put<ProjectMember>(`/api/projects/${id}/members/${userId}/role`, body).then((r) => r.data),
  removeMember: (id: number, userId: number) => api.delete(`/api/projects/${id}/members/${userId}`).then((r) => r.data),
  replaceManager: (id: number, body: ReplaceProjectManagerRequest) =>
    api.put<ProjectMember>(`/api/projects/${id}/manager`, body).then((r) => r.data),
  transferMember: (id: number, userId: number, body: TransferMemberRequest) =>
    api.post<ProjectMember>(`/api/projects/${id}/members/${userId}/transfer`, body).then((r) => r.data),

  extensions: (id: number) => api.get<ExtensionRequest[]>(`/api/projects/${id}/extension-requests`).then((r) => r.data),
  requestExtension: (id: number, body: CreateExtensionRequest, key?: string) =>
    api.post<ExtensionRequest>(`/api/projects/${id}/extension-requests`, body, idempotencyHeader(key)).then((r) => r.data),
  pendingExtensions: (pageNumber = 1) =>
    api.get<PagedResult<ExtensionRequest>>('/api/extension-requests/pending', { params: { pageNumber } }).then((r) => r.data),
  approveExtension: (id: number, body: DecideExtensionRequest) =>
    api.post<ExtensionRequest>(`/api/extension-requests/${id}/approve`, body).then((r) => r.data),
  rejectExtension: (id: number, body: DecideExtensionRequest) =>
    api.post<ExtensionRequest>(`/api/extension-requests/${id}/reject`, body).then((r) => r.data),
}
