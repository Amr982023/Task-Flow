import { EmptyState } from '@/components/ui/EmptyState'
import { activityActionLabel } from '@/lib/labels'
import { formatDateTime } from '@/lib/format'
import type { ActivityLog } from '@/types/activity/ActivityLog'

/** Turns the JSON details of a log entry into a short readable line. */
function describeDetails(details: string | null): string {
  if (!details) return ''
  try {
    const data = JSON.parse(details) as Record<string, unknown>
    return Object.entries(data)
      .filter(([, v]) => v !== null && v !== undefined)
      .map(([k, v]) => `${k.replace(/([A-Z])/g, ' $1').toLowerCase()}: ${Array.isArray(v) ? v.join(', ') || 'none' : String(v)}`)
      .join(' · ')
  } catch {
    return details
  }
}

export function ActivityList({ items }: { items: ActivityLog[] }) {
  if (items.length === 0) return <EmptyState title="No activity yet" description="Important actions such as member changes, reviews and deletions are recorded here." />

  return (
    <ul className="divide-y divide-line-soft">
      {items.map((a) => (
        <li key={a.id} className="grid gap-1 py-3 sm:grid-cols-[11rem_1fr]">
          <time className="text-[13px] text-ink-faint">{formatDateTime(a.createdAt)}</time>
          <div className="min-w-0 text-sm">
            <p><span className="font-medium">{a.actorName}</span> <span className="text-ink-soft">{activityActionLabel[a.action].toLowerCase()}</span></p>
            {describeDetails(a.details) && <p className="truncate text-[13px] text-ink-faint">{describeDetails(a.details)}</p>}
            {a.reason && <p className="text-[13px] text-ink-soft">Reason: {a.reason}</p>}
          </div>
        </li>
      ))}
    </ul>
  )
}
