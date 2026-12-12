import { useQuery } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { CreateProjectModal } from '@/components/projects/CreateProjectModal'
import { ProjectStatusBadge } from '@/components/projects/ProjectStatusBadge'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Select, TextInput } from '@/components/ui/Field'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { useIsAdmin } from '@/hooks/useAuth'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { formatDate } from '@/lib/format'
import { projectStatusLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { ProjectStatus } from '@/types/enums/ProjectStatus'

export function ProjectsPage() {
  const isAdmin = useIsAdmin()
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<ProjectStatus | ''>('')
  const [pageNumber, setPageNumber] = useState(1)
  const [creating, setCreating] = useState(false)
  const debounced = useDebouncedValue(search)

  const params = { search: debounced || undefined, status: status || undefined, pageNumber, pageSize: 20 }
  const query = useQuery({ queryKey: qk.projects(params), queryFn: () => projectsApi.list(params) })

  return (
    <>
      <PageHeader
        title="Projects"
        description={isAdmin ? 'Every project in the company.' : 'The projects you are a member of.'}
        actions={isAdmin && <Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" aria-hidden /> New project</Button>}
      />

      <div className="mb-4 flex flex-wrap gap-3">
        <TextInput className="max-w-64" placeholder="Search projects" value={search} onChange={(e) => { setSearch(e.target.value); setPageNumber(1) }} aria-label="Search projects" />
        <Select className="max-w-44" value={status} onChange={(e) => { setStatus(e.target.value as ProjectStatus | ''); setPageNumber(1) }} aria-label="Filter by status">
          <option value="">All statuses</option>
          {(Object.keys(projectStatusLabel) as ProjectStatus[]).map((s) => <option key={s} value={s}>{projectStatusLabel[s]}</option>)}
        </Select>
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <EmptyState
          title="No projects found"
          description={isAdmin ? 'Create a project, then assign a Project Manager to start adding tasks.' : 'You are not a member of any project yet.'}
          action={isAdmin && <Button onClick={() => setCreating(true)}>New project</Button>}
        />
      ) : (
        <>
          <div className="overflow-x-auto">
            <table className="w-full min-w-[40rem] border-collapse text-sm">
              <thead>
                <tr className="border-b border-line text-left text-[13px] font-medium text-ink-faint">
                  <th className="py-2 pr-3 font-medium">Project</th>
                  <th className="px-3 py-2 font-medium">Status</th>
                  <th className="px-3 py-2 font-medium">Project Manager</th>
                  <th className="px-3 py-2 text-right font-medium">Members</th>
                  <th className="px-3 py-2 text-right font-medium">Tasks</th>
                  <th className="py-2 pl-3 font-medium">Timeline</th>
                </tr>
              </thead>
              <tbody>
                {query.data.items.map((p) => (
                  <tr key={p.id} className="border-b border-line-soft hover:bg-surface">
                    <td className="py-3 pr-3"><Link to={`/projects/${p.id}`} className="font-medium hover:text-brand hover:underline">{p.name}</Link></td>
                    <td className="px-3 py-3"><ProjectStatusBadge status={p.status} /></td>
                    <td className="px-3 py-3 text-ink-soft">{p.projectManagerName ?? <span className="text-ink-faint">Not assigned</span>}</td>
                    <td className="px-3 py-3 text-right tabular-nums">{p.activeMemberCount}</td>
                    <td className="px-3 py-3 text-right tabular-nums">{p.taskCount}</td>
                    <td className="whitespace-nowrap py-3 pl-3 text-ink-soft">{formatDate(p.startDate)} to {p.endDate ? formatDate(p.endDate) : 'open'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={query.data} onChange={setPageNumber} />
        </>
      ))}

      <CreateProjectModal open={creating} onClose={() => setCreating(false)} />
    </>
  )
}
