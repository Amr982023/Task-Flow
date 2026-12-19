import { Lock } from 'lucide-react'
import { useState } from 'react'
import { TaskCard } from '@/components/board/TaskCard'
import { allTaskStatuses, lifecycleSteps, taskStatusColor, taskStatusLabel } from '@/lib/labels'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { TaskListItem } from '@/types/tasks/TaskListItem'

interface TaskBoardProps {
  tasks: TaskListItem[]
  showProject?: boolean
  /** Mark the review column as gated: only a Team Leader can move a task out of it. */
  gate?: boolean
  highlightId?: number
  /** Constrain each column's height and scroll inside it (used when the board sits behind a task panel). */
  maxColumnHeight?: string
  initialVisible?: number
  emptyHint?: string
  /** Minimum column width in px; the board scrolls sideways below the sum of five columns. */
  minColumn?: number
}

const emptyCopy: Record<ProjectTaskStatus, string> = {
  Created: 'Nothing waiting to be assigned.',
  Assigned: 'Nothing assigned yet.',
  InProgress: 'Nobody is working on a task.',
  UnderReview: 'Nothing is waiting for a decision.',
  Completed: 'Nothing completed yet.',
  Cancelled: 'Nothing cancelled.',
}

/**
 * The lifecycle as five columns. Cards open the task beside the board, so nobody loses their place.
 * Cancelled tasks sit outside the board: they are closed, not part of the flow.
 */
export function TaskBoard({ tasks, showProject, gate, highlightId, maxColumnHeight, initialVisible = 8, emptyHint, minColumn = 198 }: TaskBoardProps) {
  const [expanded, setExpanded] = useState<Record<string, boolean>>({})

  const byStatus = new Map<ProjectTaskStatus, TaskListItem[]>(allTaskStatuses.map((s) => [s, []]))
  tasks.forEach((task) => byStatus.get(task.status)?.push(task))
  const cancelled = byStatus.get('Cancelled')?.length ?? 0

  return (
    <div>
      <div className="grid gap-2.5 overflow-x-auto pb-2" style={{ gridTemplateColumns: `repeat(5, minmax(${minColumn}px, 1fr))` }}>
        {lifecycleSteps.map((status) => {
          const column = byStatus.get(status) ?? []
          const isOpen = expanded[status]
          const shown = isOpen ? column : column.slice(0, initialVisible)
          const hidden = column.length - shown.length
          const gated = gate && status === 'UnderReview'

          return (
            <section key={status} className="flex min-w-0 flex-col">
              <div
                className={
                  gated
                    ? 'mb-2 flex items-center gap-1.5 rounded-[9px] border border-[#f7dfb5] bg-warn-soft px-2 py-1.5'
                    : 'flex items-center gap-1.5 px-0.5 pb-2 pt-0.5'
                }
              >
                <span aria-hidden className="h-[7px] w-[7px] shrink-0 rounded-full" style={{ background: taskStatusColor[status] }} />
                <span className="font-display truncate text-[12.5px] font-semibold text-ink">{taskStatusLabel[status]}</span>
                <span className="font-display shrink-0 rounded-full bg-shell px-1.5 text-[10.5px] font-semibold text-ink-soft">{column.length}</span>
                {gated && <Lock className="ml-auto h-3 w-3 shrink-0 text-warn-ink" aria-hidden />}
              </div>

              <div
                className="flex flex-col gap-2 overflow-y-auto pr-0.5"
                style={maxColumnHeight ? { maxHeight: maxColumnHeight } : undefined}
              >
                {shown.map((task) => (
                  <TaskCard key={task.id} task={task} showProject={showProject} highlighted={task.id === highlightId} />
                ))}
                {column.length === 0 && (
                  <p className="rounded-[10px] border border-dashed border-line px-2.5 py-4 text-center text-[11px] leading-snug text-ink-faint">
                    {emptyHint ?? emptyCopy[status]}
                  </p>
                )}
                {hidden > 0 && (
                  <button
                    type="button"
                    onClick={() => setExpanded((e) => ({ ...e, [status]: true }))}
                    className="rounded-[9px] border border-dashed border-[#d8dde8] bg-[#fbfbfd] py-1.5 text-[11px] font-medium text-ink-soft hover:border-brand/40 hover:text-brand"
                  >
                    Show {hidden} more
                  </button>
                )}
              </div>
            </section>
          )
        })}
      </div>

      {cancelled > 0 && (
        <p className="mt-1 text-[11px] text-ink-faint">
          {cancelled} cancelled {cancelled === 1 ? 'task is' : 'tasks are'} outside the board. Open the list view to see them.
        </p>
      )}
    </div>
  )
}
