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

export function TaskTable({ tasks, showProject = false }: TaskTableProps) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-[40rem] border-collapse text-sm">
        <thead>
          <tr className="border-b border-line text-left text-[13px] font-medium text-ink-faint">
            <th className="py-2 pr-3 font-medium">Task</th>
            <th className="px-3 py-2 font-medium">Status</th>
            <th className="px-3 py-2 font-medium">Priority</th>
            <th className="px-3 py-2 font-medium">Due</th>
            <th className="py-2 pl-3 font-medium">Assigned to</th>
          </tr>
        </thead>
        <tbody>
          {tasks.map((task) => (
            <tr key={task.id} className="border-b border-line-soft transition-colors hover:bg-surface">
              <td className="max-w-[22rem] py-3 pr-3">
                <Link to={`/tasks/${task.id}`} className="block truncate font-medium text-ink hover:text-brand hover:underline">
                  {task.title}
                </Link>
                {showProject && <span className="text-[13px] text-ink-faint">{task.projectName}</span>}
              </td>
              <td className="px-3 py-3"><StatusBadge status={task.status} /></td>
              <td className="px-3 py-3"><PriorityBadge priority={task.priority} /></td>
              <td className="whitespace-nowrap px-3 py-3">
                {task.dueDate ? (
                  <span className={task.isOverdue ? 'font-medium text-danger' : 'text-ink-soft'}>
                    {formatDate(task.dueDate)}
                    {task.isOverdue && <span className="ml-1.5 rounded-[4px] bg-danger-soft px-1.5 py-0.5 text-[12px]">Overdue</span>}
                  </span>
                ) : (
                  <span className="text-ink-faint">No due date</span>
                )}
              </td>
              <td className="py-3 pl-3"><AssigneeStack assignees={task.assignees} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
