import type { ExtensionRequestStatus } from '@/types/enums/ExtensionRequestStatus'

export interface ExtensionRequest {
  id: number
  projectId: number
  requestedBy: number
  requestedByName: string
  proposedEndDate: string
  reason: string
  status: ExtensionRequestStatus
  decidedBy: number | null
  decisionReason: string | null
  requestedAt: string
  decidedAt: string | null
  rowVersion: number
}
