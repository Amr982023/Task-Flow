import { AlertTriangle } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import { getErrorMessage } from '@/lib/errors'

export function ErrorNotice({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <div role="alert" className="flex items-start gap-3 rounded-panel border border-danger/30 bg-danger-soft p-4 text-sm text-danger">
      <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden />
      <div className="flex-1">
        <p>{getErrorMessage(error)}</p>
        {onRetry && (
          <Button variant="secondary" size="sm" className="mt-2" onClick={onRetry}>Try again</Button>
        )}
      </div>
    </div>
  )
}
