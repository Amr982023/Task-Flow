import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { QueryKey } from '@tanstack/react-query'
import { getErrorMessage, isConflict } from '@/lib/errors'
import { toast } from '@/stores/toastStore'

interface ActionOptions<TData, TVars> {
  /** Message shown when the action succeeds. */
  success?: string
  /** Query keys (prefixes) to refresh after success. */
  invalidate?: QueryKey[]
  onSuccess?: (data: TData, variables: TVars) => void
}

/** A mutation with the app's defaults: error toast, optional success toast, and cache invalidation. */
export function useAction<TData, TVars = void>(fn: (variables: TVars) => Promise<TData>, options: ActionOptions<TData, TVars> = {}) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: fn,
    onSuccess: (data, variables) => {
      options.invalidate?.forEach((key) => queryClient.invalidateQueries({ queryKey: key }))
      if (options.success) toast.success(options.success)
      options.onSuccess?.(data, variables)
    },
    onError: (error) => {
      toast.error(getErrorMessage(error))
      // A conflict means the screen shows stale data (someone else changed it): reload what is on screen.
      if (isConflict(error)) queryClient.invalidateQueries()
    },
  })
}
