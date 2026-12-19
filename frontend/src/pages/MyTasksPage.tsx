import { useQuery } from '@tanstack/react-query'
import { LayoutGrid, List } from 'lucide-react'
import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { tasksApi } from '@/api/tasks'
import { TaskBoard } from '@/components/board/TaskBoard'
import { TaskTable } from '@/components/tasks/TaskTable'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { TextInput } from '@/components/ui/Field'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { qk } from '@/lib/queryKeys'

export function MyTasksPage() {
  const [params] = useSearchParams()
  const [search, setSearch] = useState(params.get('search') ?? '')
  const [overdue, setOverdue] = useState(false)
  const [view, setView] = useState<'board' | 'list'>('board')
  const [pageNumber, setPageNumber] = useState(1)
  const debouncedSearch = useDebouncedValue(search)

  const query = useQuery({
    queryKey: qk.myTasks({ search: debouncedSearch, overdue, pageNumber, view }),
    queryFn: () => tasksApi.listMine({
      search: debouncedSearch || undefined,
      overdue: overdue || undefined,
      pageNumber,
      pageSize: view === 'board' ? 200 : 20,
    }),
  })

  const reset = (fn: () => void) => { fn(); setPageNumber(1) }

  return (
    <>
      <PageHeader
        title="My tasks"
        description="Everything assigned to you, across all your projects. Each card sits in the state it is in."
        actions={
          <div className="inline-flex items-center gap-0.5 rounded-[10px] bg-shell p-[3px]">
            {([['board', 'Board', LayoutGrid], ['list', 'List', List]] as const).map(([id, label, Icon]) => (
              <button
                key={id}
                type="button"
                onClick={() => reset(() => setView(id))}
                aria-pressed={view === id}
                className={
                  view === id
                    ? 'flex items-center gap-1.5 rounded-[7px] bg-surface px-2.5 py-1.5 text-[12px] font-medium text-ink shadow-[0_1px_2px_rgba(16,24,40,0.08)]'
                    : 'flex items-center gap-1.5 rounded-[7px] px-2.5 py-1.5 text-[12px] font-medium text-ink-faint hover:text-ink'
                }
              >
                <Icon className="h-3.5 w-3.5" aria-hidden /> {label}
              </button>
            ))}
          </div>
        }
      />

      <div className="mb-3 flex flex-wrap items-center gap-2">
        <TextInput
          className="max-w-60"
          placeholder="Search by title"
          value={search}
          onChange={(e) => reset(() => setSearch(e.target.value))}
          aria-label="Search tasks"
        />
        <Button variant={overdue ? 'primary' : 'secondary'} size="sm" onClick={() => reset(() => setOverdue((v) => !v))} aria-pressed={overdue}>
          Overdue only
        </Button>
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <EmptyState
          title="Nothing here"
          description="No task matches this. Tasks appear when a Team Leader or Project Manager assigns them to you."
        />
      ) : view === 'board' ? (
        <TaskBoard tasks={query.data.items} showProject />
      ) : (
        <div className="card px-4 py-2">
          <TaskTable tasks={query.data.items} showProject />
          <Pagination page={query.data} onChange={setPageNumber} />
        </div>
      ))}
    </>
  )
}
