import { useQuery } from '@tanstack/react-query'
import { LayoutGrid, List, Plus } from 'lucide-react'
import { useState } from 'react'
import { tasksApi } from '@/api/tasks'
import { TaskBoard } from '@/components/board/TaskBoard'
import { CreateTaskModal } from '@/components/projects/CreateTaskModal'
import { TaskTable } from '@/components/tasks/TaskTable'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { TextInput } from '@/components/ui/Field'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { useCurrentUser } from '@/hooks/useAuth'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import type { ProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'
import type { Project } from '@/types/projects/Project'

type Chip = 'all' | 'mine' | 'overdue' | 'review'

/**
 * The project's tasks. The board is the default view because the lifecycle is the product;
 * the list stays one click away for scanning and paging through a long project.
 */
export function ProjectBoardTab({ project, permissions }: { project: Project; permissions: ProjectPermissions }) {
  const me = useCurrentUser()
  const [view, setView] = useState<'board' | 'list'>('board')
  const [chip, setChip] = useState<Chip>('all')
  const [search, setSearch] = useState('')
  const [pageNumber, setPageNumber] = useState(1)
  const [creating, setCreating] = useState(false)
  const debounced = useDebouncedValue(search)

  const query = useQuery({
    queryKey: qk.projectTasks(project.id, { chip, search: debounced, pageNumber, view }),
    queryFn: () => tasksApi.listByProject(project.id, {
      status: chip === 'review' ? 'UnderReview' : undefined,
      overdue: chip === 'overdue' ? true : undefined,
      search: debounced || undefined,
      pageNumber,
      pageSize: view === 'board' ? 200 : 20,
    }),
  })

  const canCreate = permissions.canManageTasks && project.status === 'Active'
  const reset = (fn: () => void) => { fn(); setPageNumber(1) }

  const tasks = (query.data?.items ?? []).filter((t) => chip !== 'mine' || t.assignees.some((a) => a.id === me?.id))

  const chips: { id: Chip; label: string }[] = [
    { id: 'all', label: 'All tasks' },
    { id: 'mine', label: 'Assigned to me' },
    { id: 'overdue', label: 'Overdue' },
    ...(permissions.canReview ? [{ id: 'review' as Chip, label: 'Waiting on my review' }] : []),
  ]

  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap items-center gap-1.5">
        {chips.map((c) => (
          <button
            key={c.id}
            type="button"
            onClick={() => reset(() => setChip(c.id))}
            aria-pressed={chip === c.id}
            className={
              chip === c.id
                ? 'inline-flex h-7 items-center rounded-[8px] bg-ink px-2.5 text-[12px] font-medium text-white'
                : 'inline-flex h-7 items-center rounded-[8px] border border-line bg-surface px-2.5 text-[12px] font-medium text-ink-soft hover:border-[#d0d5dd] hover:text-ink'
            }
          >
            {c.label}
          </button>
        ))}

        <div className="ml-auto flex items-center gap-2">
          <div className="w-44">
            <TextInput
              className="h-7 rounded-[8px] text-[12px]"
              placeholder="Search tasks"
              value={search}
              onChange={(e) => reset(() => setSearch(e.target.value))}
              aria-label="Search tasks"
            />
          </div>
          <div className="inline-flex items-center gap-0.5 rounded-[9px] bg-shell p-[3px]">
            {([['board', LayoutGrid, 'Board'], ['list', List, 'List']] as const).map(([id, Icon, label]) => (
              <button
                key={id}
                type="button"
                onClick={() => reset(() => setView(id))}
                aria-pressed={view === id}
                aria-label={label}
                className={
                  view === id
                    ? 'flex items-center gap-1.5 rounded-[7px] bg-surface px-2 py-1 text-[11.5px] font-medium text-ink shadow-[0_1px_2px_rgba(16,24,40,0.08)]'
                    : 'flex items-center gap-1.5 rounded-[7px] px-2 py-1 text-[11.5px] font-medium text-ink-faint hover:text-ink'
                }
              >
                <Icon className="h-3.5 w-3.5" aria-hidden /> {label}
              </button>
            ))}
          </div>
          {canCreate && <Button size="sm" onClick={() => setCreating(true)}><Plus className="h-3.5 w-3.5" aria-hidden /> New task</Button>}
        </div>
      </div>

      {!project.hasProjectManager && permissions.canManageTasks && (
        <p className="rounded-[10px] border border-[#f7dfb5] bg-warn-soft px-3 py-2 text-[12px] text-warn-ink">
          This project has no Project Manager, so tasks cannot be created yet. An administrator can assign one in the Members tab.
        </p>
      )}
      {project.status !== 'Active' && (
        <p className="rounded-[10px] border border-line bg-shell px-3 py-2 text-[12px] text-ink-soft">
          This project is {project.status.toLowerCase()}, so its tasks can no longer change.
        </p>
      )}

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}

      {query.data && (tasks.length === 0 ? (
        <EmptyState
          title={chip === 'all' ? 'No tasks yet' : 'No task matches this filter'}
          description={permissions.isEmployee ? 'Tasks assigned to you appear here.' : 'Create the first task, assign it to an employee, and it starts moving through the lifecycle.'}
          action={canCreate && chip === 'all' ? <Button size="sm" onClick={() => setCreating(true)}>New task</Button> : undefined}
        />
      ) : view === 'board' ? (
        <TaskBoard tasks={tasks} gate={permissions.canReview} />
      ) : (
        <div className="card px-4 py-2">
          <TaskTable tasks={tasks} />
          <Pagination page={query.data} onChange={setPageNumber} />
        </div>
      ))}

      <CreateTaskModal projectId={project.id} open={creating} onClose={() => setCreating(false)} />
    </div>
  )
}
