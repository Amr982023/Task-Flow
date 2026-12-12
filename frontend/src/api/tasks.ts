import { api, idempotencyHeader } from '@/api/client'
import type { PagedResult } from '@/types/common/PagedResult'
import type { TaskListItem } from '@/types/tasks/TaskListItem'
import type { TaskDetails } from '@/types/tasks/TaskDetails'
import type { TaskQuery } from '@/types/tasks/TaskQuery'
import type { CreateTaskRequest } from '@/types/tasks/CreateTaskRequest'
import type { UpdateTaskRequest } from '@/types/tasks/UpdateTaskRequest'
import type { ChangeAssigneesRequest } from '@/types/tasks/ChangeAssigneesRequest'
import type { ReasonRequest } from '@/types/tasks/ReasonRequest'
import type { RejectTaskRequest } from '@/types/tasks/RejectTaskRequest'
import type { RejectAssignmentRequest } from '@/types/tasks/RejectAssignmentRequest'
import type { AssignmentRejection } from '@/types/tasks/AssignmentRejection'
import type { HandleRejectionRequest } from '@/types/tasks/HandleRejectionRequest'
import type { AddDependencyRequest } from '@/types/tasks/AddDependencyRequest'
import type { TaskHistory } from '@/types/tasks/TaskHistory'
import type { TaskComment } from '@/types/tasks/TaskComment'
import type { CreateCommentRequest } from '@/types/tasks/CreateCommentRequest'
import type { TaskAttachment } from '@/types/tasks/TaskAttachment'

export const tasksApi = {
  listByProject: (projectId: number, params: TaskQuery) =>
    api.get<PagedResult<TaskListItem>>(`/api/projects/${projectId}/tasks`, { params }).then((r) => r.data),
  listMine: (params: TaskQuery) => api.get<PagedResult<TaskListItem>>('/api/tasks/mine', { params }).then((r) => r.data),
  create: (projectId: number, body: CreateTaskRequest, key?: string) =>
    api.post<TaskDetails>(`/api/projects/${projectId}/tasks`, body, idempotencyHeader(key)).then((r) => r.data),
  get: (id: number) => api.get<TaskDetails>(`/api/tasks/${id}`).then((r) => r.data),
  update: (id: number, body: UpdateTaskRequest) => api.put<TaskDetails>(`/api/tasks/${id}`, body).then((r) => r.data),
  changeAssignees: (id: number, body: ChangeAssigneesRequest) =>
    api.put<TaskDetails>(`/api/tasks/${id}/assignees`, body).then((r) => r.data),
  cancel: (id: number, body: ReasonRequest) => api.post<TaskDetails>(`/api/tasks/${id}/cancel`, body).then((r) => r.data),
  remove: (id: number, body: ReasonRequest) => api.delete(`/api/tasks/${id}`, { data: body }).then((r) => r.data),
  history: (id: number) => api.get<TaskHistory>(`/api/tasks/${id}/history`).then((r) => r.data),
  addDependency: (id: number, body: AddDependencyRequest) =>
    api.post<TaskDetails>(`/api/tasks/${id}/dependencies`, body).then((r) => r.data),
  removeDependency: (id: number, predecessorId: number) =>
    api.delete<TaskDetails>(`/api/tasks/${id}/dependencies/${predecessorId}`).then((r) => r.data),

  // workflow
  start: (id: number, rowVersion?: number) => api.post<TaskDetails>(`/api/tasks/${id}/start`, { rowVersion }).then((r) => r.data),
  submit: (id: number, rowVersion?: number) => api.post<TaskDetails>(`/api/tasks/${id}/submit`, { rowVersion }).then((r) => r.data),
  approve: (id: number, rowVersion?: number) => api.post<TaskDetails>(`/api/tasks/${id}/approve`, { rowVersion }).then((r) => r.data),
  reject: (id: number, body: RejectTaskRequest) => api.post<TaskDetails>(`/api/tasks/${id}/reject`, body).then((r) => r.data),
  rejectAssignment: (id: number, body: RejectAssignmentRequest) =>
    api.post<AssignmentRejection>(`/api/tasks/${id}/reject-assignment`, body).then((r) => r.data),
  rejections: (projectId: number) =>
    api.get<PagedResult<AssignmentRejection>>(`/api/projects/${projectId}/assignment-rejections`).then((r) => r.data),
  handleRejection: (id: number, body: HandleRejectionRequest) =>
    api.post<AssignmentRejection>(`/api/assignment-rejections/${id}/handle`, body).then((r) => r.data),

  // comments
  comments: (taskId: number, pageNumber = 1) =>
    api.get<PagedResult<TaskComment>>(`/api/tasks/${taskId}/comments`, { params: { pageNumber, pageSize: 50 } }).then((r) => r.data),
  addComment: (taskId: number, body: CreateCommentRequest, key?: string) =>
    api.post<TaskComment>(`/api/tasks/${taskId}/comments`, body, idempotencyHeader(key)).then((r) => r.data),
  deleteComment: (commentId: number) => api.delete(`/api/comments/${commentId}`).then((r) => r.data),

  // attachments
  attachments: (taskId: number) => api.get<TaskAttachment[]>(`/api/tasks/${taskId}/attachments`).then((r) => r.data),
  upload: (taskId: number, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return api
      .post<TaskAttachment>(`/api/tasks/${taskId}/attachments`, form, { headers: { 'Content-Type': 'multipart/form-data' } })
      .then((r) => r.data)
  },
  download: (attachmentId: number) =>
    api.get<Blob>(`/api/attachments/${attachmentId}/download`, { responseType: 'blob' }).then((r) => r.data),
  deleteAttachment: (attachmentId: number) => api.delete(`/api/attachments/${attachmentId}`).then((r) => r.data),
}
