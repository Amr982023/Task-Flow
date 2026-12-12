import type { ReviewDecision } from '@/types/enums/ReviewDecision'

export interface TaskReview {
  id: number
  reviewerUserId: number
  reviewerName: string
  decision: ReviewDecision
  reason: string | null
  reviewedAt: string
}
