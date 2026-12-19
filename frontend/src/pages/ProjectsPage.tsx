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
import { Section } from '@/components/ui/Section'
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
        actions={isAdmin && <Button onClick={() => setCreating(true)}><Plus className="h-3.5 w-3.5" aria-hidden /> New project</Button>}
      />

      <div className="mb-3 flex flex-wrap items-center gap-2">
        <TextInput className="max-w-64" placeholder="Search projects" value={search} onChange={(e) => { setSearch(e.target.value); setPageNumber(1) }} aria-label="Search projects" />
        <Select className="max-w-40" value={status} onChange={(e) => { setStatus(e.target.value as ProjectStatus | ''); setPageNumber(1) }} aria-label="Filter by status">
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
        <Section flush>
          <div className="overflow-x-auto">
            <table className="w-full min-w-[44rem] border-collapse text-[12.5px]">
              <thead>
                <tr className="border-b border-line-soft text-left text-[11px] font-semibold uppercase tracking-[0.05em] text-ink-faint">
                  <th className="px-4 py-2 font-semibold">Project</th>
                  <th className="px-3 py-2 font-semibold">Status</th>
                  <th className="px-3 py-2 font-semibold">Project Manager</th>
                  <th className="px-3 py-2 text-right font-semibold">Members</th>
                  <th className="px-3 py-2 text-right font-semibold">Tasks</th>
                  <th className="px-4 py-2 font-semibold">Timeline</th>
                </tr>
              </thead>
              <tbody>
                {query.data.items.map((p) => (
                  <tr key={p.id} className="border-b border-line-soft last:border-0 hover:bg-[#fbfbfd]">
                    <td className="px-4 py-2.5"><Link to={`/projects/${p.id}`} className="font-medium text-ink hover:text-brand hover:underline">{p.name}</Link></td>
                    <td className="px-3 py-2.5"><ProjectStatusBadge status={p.status} /></td>
                    <td className="px-3 py-2.5 text-ink-soft">{p.projectManagerName ?? <span className="text-ink-faint">Not assigned</span>}</td>
                    <td className="num px-3 py-2.5 text-right">{p.activeMemberCount}</td>
                    <td className="num px-3 py-2.5 text-right">{p.taskCount}</td>
                    <td className="whitespace-nowrap px-4 py-2.5 text-ink-soft">{formatDate(p.startDate)} to {p.endDate ? formatDate(p.endDate) : 'open'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="px-4 pb-3"><Pagination page={query.data} onChange={setPageNumber} /></div>
        </Section>
      ))}

      <CreateProjectModal open={creating} onClose={() => setCreating(false)} />
    </>
  )
}
