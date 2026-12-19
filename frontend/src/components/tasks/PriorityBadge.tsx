import { priorityLabel } from '@/lib/labels'
import type { TaskPriority } from '@/types/enums/TaskPriority'

const level: Record<TaskPriority, number> = { Low: 1, Medium: 2, High: 3, Critical: 4 }

/** Four bars filled from the left: readable at a glance without spending a colour on each level. */
export function PriorityBadge({ priority }: { priority: TaskPriority }) {
  const filled = level[priority]
  const tone = priority === 'Critical' ? 'var(--color-danger)' : priority === 'High' ? 'var(--color-st-review)' : 'var(--color-st-created)'

  return (
    <span className="inline-flex items-center gap-1 whitespace-nowrap text-[11px] font-medium text-ink-faint">
      <span aria-hidden className="flex items-end gap-[2px]">
        {[1, 2, 3, 4].map((i) => (
          <span
            key={i}
            className="w-[3px] rounded-[1px]"
            style={{ height: 4 + i * 2.4, background: i <= filled ? tone : 'var(--color-line)' }}
          />
        ))}
      </span>
      {priorityLabel[priority]}
    </span>
  )
}
