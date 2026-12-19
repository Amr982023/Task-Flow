import { Link } from 'react-router-dom'
import { lifecycleSteps, taskStatusColor, taskStatusLabel } from '@/lib/labels'
import type { StatusCount } from '@/types/dashboards/StatusCount'

interface FlowStripProps {
  counts: StatusCount[]
  /** Where "Open the board" points; the link is hidden when there is nowhere to go. */
  to?: string
  title?: string
  description?: string
}

/**
 * The lifecycle as five buckets. A task can only move one step at a time, so the strip reads left to right
 * and the bar under each count shows how much of the work is sitting there.
 */
export function FlowStrip({ counts, to, title = 'Where the work sits', description = 'Counts by lifecycle state. A task can only move one step at a time.' }: FlowStripProps) {
  const byStatus = new Map(counts.map((c) => [c.status, c.count]))
  const total = counts.reduce((sum, c) => sum + c.count, 0)
  const peak = Math.max(1, ...lifecycleSteps.map((s) => byStatus.get(s) ?? 0))
  const cancelled = byStatus.get('Cancelled') ?? 0

  return (
    <section className="card">
      <div className="flex items-start justify-between gap-3 border-b border-line-soft px-4 py-3">
        <div>
          <h2 className="text-[13.5px] font-semibold text-ink">{title}</h2>
          <p className="mt-0.5 text-[12px] text-ink-faint">{description}</p>
        </div>
        {to && <Link to={to} className="shrink-0 text-[12px] font-medium text-brand hover:underline">Open the board</Link>}
      </div>
      <div className="grid grid-cols-5 gap-2 px-4 py-3.5">
        {lifecycleSteps.map((status) => {
          const count = byStatus.get(status) ?? 0
          const height = 6 + Math.round((count / peak) * 34)
          return (
            <div key={status} className="flex min-w-0 flex-col justify-end">
              <p className="num text-[20px] font-semibold leading-none text-ink">{count}</p>
              <p className="mt-1 flex items-center gap-1 truncate text-[11px] text-ink-faint">
                <span aria-hidden className="h-1.5 w-1.5 shrink-0 rounded-full" style={{ background: taskStatusColor[status] }} />
                {taskStatusLabel[status]}
              </p>
              <div aria-hidden className="mt-2 flex items-end" style={{ height: 40 }}>
                <span
                  className="w-full rounded-t-[4px]"
                  style={{ height, background: taskStatusColor[status], opacity: count === 0 ? 0.25 : 0.85 }}
                />
              </div>
            </div>
          )
        })}
      </div>
      <p className="border-t border-line-soft px-4 py-2 text-[11.5px] text-ink-faint">
        {total === 0 ? 'No tasks yet.' : `${total} tasks in total`}
        {cancelled > 0 && `, ${cancelled} cancelled outside the flow`}.
      </p>
    </section>
  )
}
