import type { ReactNode } from 'react'

interface EmptyStateProps {
  title: string
  description?: string
  action?: ReactNode
}

/** An empty screen is an invitation to act: say what is missing and what to do about it. */
export function EmptyState({ title, description, action }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-start gap-1.5 rounded-[11px] border border-dashed border-line bg-[#fbfbfd] px-4 py-8">
      <h3 className="text-ink">{title}</h3>
      {description && <p className="max-w-prose text-[12.5px] text-ink-soft">{description}</p>}
      {action && <div className="mt-1.5">{action}</div>}
    </div>
  )
}
