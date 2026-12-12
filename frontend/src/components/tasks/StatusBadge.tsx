import clsx from 'clsx'
import { taskStatusColor, taskStatusLabel } from '@/lib/labels'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

export function StatusBadge({ status }: { status: ProjectTaskStatus }) {
  const color = taskStatusColor[status]

  return (
    <span className="inline-flex items-center gap-1.5 whitespace-nowrap text-[13px] font-medium">
      <span
        aria-hidden
        className="h-2.5 w-2.5 rounded-full"
        // "Created" is a hollow dot: nobody owns the task yet.
        style={status === 'Created' ? { border: `2px solid ${color}` } : { background: color }}
      />
      <span className={clsx(status === 'Cancelled' ? 'text-ink-faint line-through' : 'text-ink')}>{taskStatusLabel[status]}</span>
    </span>
  )
}
