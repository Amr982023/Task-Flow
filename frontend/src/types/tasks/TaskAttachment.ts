export interface TaskAttachment {
  id: number
  taskId: number
  uploadedBy: number
  uploadedByName: string
  fileName: string
  contentType: string | null
  fileSize: number | null
  uploadedAt: string
}
