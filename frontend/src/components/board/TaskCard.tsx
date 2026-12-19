import clsx from 'clsx'
import { Link } from 'react-router-dom'
import { AssigneeStack } from '@/components/tasks/AssigneeList'
import { PriorityBadge } from '@/components/tasks/PriorityBadge'
import { formatDate } from '@/lib/format'
import type { TaskListItem } from '@/types/tasks/TaskListItem'

/** One task as it sits in its column: state, title, who owns it, when it is due. */
export function TaskCard({ task, showProject = false, highlighted = false }: { task: TaskListItem; showProject?: boolean; highlighted?: boolean }) {
  const review = task.status === 'UnderReview'
  const done = task.status === 'Completed'

  return (
    <Link
      to={`/tasks/${task.id}`}
      aria-current={highlighted ? 'true' : undefined}
      className={clsx(
        'group relative block rounded-[11px] border bg-surface px-2.5 py-2 shadow-card transition',
        'hover:border-[#c9cfdd] hover:shadow-[0_6px_18px_-10px_rgba(16,24,40,0.35)]',
        review ? 'border-[#f7dfb5] bg-[#fffdf8]' : 'border-line',
        highlighted && 'border-brand ring-2 ring-brand/25',
        done && 'opacity-75',
      )}
    >
      {review && <span aria-hidden className="absolute bottom-2.5 left-0 top-2.5 w-[2.5px] rounded-r-[3px] bg-st-review" />}
      <p className="font-display text-[10px] tracking-[0.02em] text-ink-faint">
        TF-{task.id}
        {showProject && <span className="text-ink-faint"> · {task.projectName}</span>}
      </p>
      <p className={clsx('mt-1 text-[12.5px] font-semibold leading-snug', done ? 'text-ink-soft' : 'text-ink')}>{task.title}</p>
      <div className="mt-2 flex items-center gap-1.5">
        <PriorityBadge priority={task.priority} />
        <span aria-hidden className="h-[2px] w-[2px] rounded-full bg-[#d0d5dd]" />
        <span className={clsx('text-[11px]', task.isOverdue ? 'font-semibold text-danger' : 'text-ink-faint')}>
          {task.dueDate ? formatDate(task.dueDate) : 'No due date'}
        </span>
      </div>
      <div className="mt-2 flex items-center gap-2 border-t border-line-soft pt-1.5">
        <AssigneeStack assignees={task.assignees} max={3} />
        <span className="ml-auto text-[10.5px] text-ink-faint">{review ? 'Awaiting decision' : done ? 'Closed' : ''}</span>
      </div>
    </Link>
  )
}
