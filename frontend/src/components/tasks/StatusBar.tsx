import { allTaskStatuses, taskStatusColor, taskStatusLabel } from '@/lib/labels'
import type { StatusCount } from '@/types/dashboards/StatusCount'

interface StatusBarProps {
  counts: StatusCount[]
  height?: number
  legend?: boolean
}

/** The signature graphic of TaskFlow: how the work of a project (or a person) is spread across the lifecycle. */
export function StatusBar({ counts, height = 8, legend = false }: StatusBarProps) {
  const byStatus = new Map(counts.map((c) => [c.status, c.count]))
  const total = counts.reduce((sum, c) => sum + c.count, 0)
  const summary = allTaskStatuses.map((s) => `${byStatus.get(s) ?? 0} ${taskStatusLabel[s].toLowerCase()}`).join(', ')

  return (
    <div>
      <div
        role="img"
        aria-label={total === 0 ? 'No tasks yet' : summary}
        className="flex w-full overflow-hidden rounded-full bg-line-soft"
        style={{ height }}
      >
        {allTaskStatuses.map((status) => {
          const count = byStatus.get(status) ?? 0
          if (count === 0) return null
          return (
            <span
              key={status}
              title={`${taskStatusLabel[status]}: ${count}`}
              style={{ width: `${(count / total) * 100}%`, background: taskStatusColor[status] }}
              className="border-r border-surface last:border-r-0"
            />
          )
        })}
      </div>

      {legend && (
        <ul className="mt-3 flex flex-wrap gap-x-5 gap-y-1.5 text-[13px] text-ink-soft">
          {allTaskStatuses.map((status) => (
            <li key={status} className="flex items-center gap-1.5">
              <span aria-hidden className="h-2 w-2 rounded-full" style={{ background: taskStatusColor[status] }} />
              {taskStatusLabel[status]}
              <span className="font-medium tabular-nums text-ink">{byStatus.get(status) ?? 0}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
