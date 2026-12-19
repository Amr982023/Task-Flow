import { Link } from 'react-router-dom'
import { formatDate } from '@/lib/format'
import { AssigneeStack } from '@/components/tasks/AssigneeList'
import { PriorityBadge } from '@/components/tasks/PriorityBadge'
import { StatusBadge } from '@/components/tasks/StatusBadge'
import type { TaskListItem } from '@/types/tasks/TaskListItem'

interface TaskTableProps {
  tasks: TaskListItem[]
  showProject?: boolean
}

/** The list view of the board: same data, same pills, one row per task. */
export function TaskTable({ tasks, showProject = false }: TaskTableProps) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-[38rem] border-collapse text-[12.5px]">
        <thead>
          <tr className="border-b border-line-soft text-left text-[11px] font-semibold uppercase tracking-[0.05em] text-ink-faint">
            <th className="py-2 pr-3 font-semibold">Task</th>
            <th className="px-3 py-2 font-semibold">State</th>
            <th className="px-3 py-2 font-semibold">Priority</th>
            <th className="px-3 py-2 font-semibold">Due</th>
            <th className="py-2 pl-3 font-semibold">Assigned to</th>
          </tr>
        </thead>
        <tbody>
          {tasks.map((task) => (
            <tr key={task.id} className="border-b border-line-soft transition-colors last:border-0 hover:bg-[#fbfbfd]">
              <td className="max-w-[22rem] py-2.5 pr-3">
                <Link to={`/tasks/${task.id}`} className="block truncate font-medium text-ink hover:text-brand hover:underline">
                  {task.title}
                </Link>
                <span className="font-display text-[10.5px] text-ink-faint">
                  TF-{task.id}{showProject && ` · ${task.projectName}`}
                </span>
              </td>
              <td className="px-3 py-2.5"><StatusBadge status={task.status} /></td>
              <td className="px-3 py-2.5"><PriorityBadge priority={task.priority} /></td>
              <td className="whitespace-nowrap px-3 py-2.5">
                {task.dueDate ? (
                  <span className={task.isOverdue ? 'font-medium text-danger' : 'text-ink-soft'}>{formatDate(task.dueDate)}</span>
                ) : (
                  <span className="text-ink-faint">No due date</span>
                )}
              </td>
              <td className="py-2.5 pl-3"><AssigneeStack assignees={task.assignees} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
