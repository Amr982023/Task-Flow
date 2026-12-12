import axios from 'axios'
import type { ApiProblem } from '@/types/common/ApiProblem'

/** The RFC 7807 problem the API returns for every failure, or null for network errors. */
export function getApiProblem(error: unknown): ApiProblem | null {
  if (axios.isAxiosError(error) && error.response?.data && typeof error.response.data === 'object') {
    const data = error.response.data as Partial<ApiProblem>
    if (data.code || data.detail) return data as ApiProblem
  }
  return null
}

export function getErrorMessage(error: unknown): string {
  const problem = getApiProblem(error)
  if (problem?.detail) return problem.detail

  if (axios.isAxiosError(error)) {
    if (!error.response) return 'The server is not reachable. Check your connection and try again.'
    if (error.response.status === 400 && error.response.data?.errors) {
      const first = Object.values(error.response.data.errors as Record<string, string[]>)[0]
      if (first?.[0]) return first[0]
    }
  }
  return 'Something went wrong. Please try again.'
}

/** 409 = somebody else changed the same record (or a business conflict). */
export function isConflict(error: unknown): boolean {
  return axios.isAxiosError(error) && error.response?.status === 409
}
