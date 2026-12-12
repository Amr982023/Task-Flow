import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { tasksApi } from '@/api/tasks'
import { TaskTable } from '@/components/tasks/TaskTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Checkbox, Select, TextInput } from '@/components/ui/Field'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { allTaskStatuses, taskStatusLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

export function MyTasksPage() {
  const [status, setStatus] = useState<ProjectTaskStatus | ''>('')
  const [overdue, setOverdue] = useState(false)
  const [search, setSearch] = useState('')
  const [pageNumber, setPageNumber] = useState(1)
  const debouncedSearch = useDebouncedValue(search)

  const params = { status: status || undefined, overdue: overdue || undefined, search: debouncedSearch || undefined, pageNumber, pageSize: 20 }
  const query = useQuery({ queryKey: qk.myTasks(params), queryFn: () => tasksApi.listMine(params) })

  return (
    <>
      <PageHeader title="My tasks" description="Everything assigned to you, across all your projects. Open tasks come first." />

      <div className="mb-4 flex flex-wrap items-center gap-3">
        <TextInput className="max-w-64" placeholder="Search by title" value={search} onChange={(e) => { setSearch(e.target.value); setPageNumber(1) }} aria-label="Search tasks" />
        <Select className="max-w-48" value={status} onChange={(e) => { setStatus(e.target.value as ProjectTaskStatus | ''); setPageNumber(1) }} aria-label="Filter by status">
          <option value="">All statuses</option>
          {allTaskStatuses.map((s) => <option key={s} value={s}>{taskStatusLabel[s]}</option>)}
        </Select>
        <Checkbox label="Overdue only" checked={overdue} onChange={(e) => { setOverdue(e.target.checked); setPageNumber(1) }} />
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (
        query.data.items.length === 0 ? (
          <EmptyState title="Nothing here" description="No task matches these filters. Tasks appear when a Team Leader or Project Manager assigns them to you." />
        ) : (
          <>
            <TaskTable tasks={query.data.items} showProject />
            <Pagination page={query.data} onChange={setPageNumber} />
          </>
        )
      )}
    </>
  )
}
