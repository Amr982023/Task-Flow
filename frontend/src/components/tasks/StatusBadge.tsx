import clsx from 'clsx'
import { taskStatusLabel } from '@/lib/labels'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

/** The lifecycle state as a tinted pill: dot, word, and the same colour everywhere it appears. */
export function StatusBadge({ status, className }: { status: ProjectTaskStatus; className?: string }) {
  return (
    <span className={clsx('pill', `st-${status}`, className)}>
      <i aria-hidden />
      {taskStatusLabel[status]}
    </span>
  )
}
