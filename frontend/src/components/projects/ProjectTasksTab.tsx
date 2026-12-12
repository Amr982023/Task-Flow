import { useQuery } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useState } from 'react'
import { tasksApi } from '@/api/tasks'
import { CreateTaskModal } from '@/components/projects/CreateTaskModal'
import { TaskTable } from '@/components/tasks/TaskTable'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Checkbox, Select, TextInput } from '@/components/ui/Field'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { allPriorities, allTaskStatuses, priorityLabel, taskStatusLabel } from '@/lib/labels'
import type { ProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { TaskPriority } from '@/types/enums/TaskPriority'
import type { Project } from '@/types/projects/Project'

export function ProjectTasksTab({ project, permissions }: { project: Project; permissions: ProjectPermissions }) {
  const [status, setStatus] = useState<ProjectTaskStatus | ''>('')
  const [priority, setPriority] = useState<TaskPriority | ''>('')
  const [overdue, setOverdue] = useState(false)
  const [search, setSearch] = useState('')
  const [pageNumber, setPageNumber] = useState(1)
  const [creating, setCreating] = useState(false)
  const debounced = useDebouncedValue(search)

  const params = { status: status || undefined, priority: priority || undefined, overdue: overdue || undefined, search: debounced || undefined, pageNumber, pageSize: 20 }
  const query = useQuery({ queryKey: qk.projectTasks(project.id, params), queryFn: () => tasksApi.listByProject(project.id, params) })

  const canCreate = permissions.canManageTasks && project.status === 'Active'
  const reset = (fn: () => void) => { fn(); setPageNumber(1) }

  return (
    <div className="pt-5">
      <div className="mb-4 flex flex-wrap items-center gap-3">
        <TextInput className="max-w-60" placeholder="Search by title" value={search} onChange={(e) => reset(() => setSearch(e.target.value))} aria-label="Search tasks" />
        <Select className="max-w-44" value={status} onChange={(e) => reset(() => setStatus(e.target.value as ProjectTaskStatus | ''))} aria-label="Filter by status">
          <option value="">All statuses</option>
          {allTaskStatuses.map((s) => <option key={s} value={s}>{taskStatusLabel[s]}</option>)}
        </Select>
        <Select className="max-w-40" value={priority} onChange={(e) => reset(() => setPriority(e.target.value as TaskPriority | ''))} aria-label="Filter by priority">
          <option value="">All priorities</option>
          {allPriorities.map((p) => <option key={p} value={p}>{priorityLabel[p]}</option>)}
        </Select>
        <Checkbox label="Overdue only" checked={overdue} onChange={(e) => reset(() => setOverdue(e.target.checked))} />
        {canCreate && (
          <Button className="ml-auto" onClick={() => setCreating(true)}><Plus className="h-4 w-4" aria-hidden /> New task</Button>
        )}
      </div>

      {!project.hasProjectManager && permissions.canManageTasks && (
        <p className="mb-4 rounded-control bg-warn-soft px-3 py-2 text-sm text-[#7a5200]">
          This project has no Project Manager, so tasks cannot be created yet. An administrator can assign one in the Members tab.
        </p>
      )}

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <EmptyState
          title="No tasks to show"
          description={permissions.isEmployee ? 'Tasks assigned to you appear here.' : 'Create the first task, assign it to an employee and it starts moving through the lifecycle.'}
          action={canCreate && <Button onClick={() => setCreating(true)}>New task</Button>}
        />
      ) : (
        <>
          <TaskTable tasks={query.data.items} />
          <Pagination page={query.data} onChange={setPageNumber} />
        </>
      ))}

      <CreateTaskModal projectId={project.id} open={creating} onClose={() => setCreating(false)} />
    </div>
  )
}
