import type { ReactNode } from 'react'

interface EmptyStateProps {
  title: string
  description?: string
  action?: ReactNode
}

/** An empty screen is an invitation to act: say what is missing and what to do about it. */
export function EmptyState({ title, description, action }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-start gap-2 border-y border-dashed border-line px-1 py-10">
      <h3 className="text-ink">{title}</h3>
      {description && <p className="max-w-prose text-sm text-ink-soft">{description}</p>}
      {action && <div className="mt-1">{action}</div>}
    </div>
  )
}
