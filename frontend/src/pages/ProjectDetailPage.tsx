import { useQuery } from '@tanstack/react-query'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { ProjectActivityTab } from '@/components/projects/ProjectActivityTab'
import { ProjectBoardTab } from '@/components/projects/ProjectBoardTab'
import { ProjectDashboardTab } from '@/components/projects/ProjectDashboardTab'
import { ProjectMembersTab } from '@/components/projects/ProjectMembersTab'
import { ProjectRequestsTab } from '@/components/projects/ProjectRequestsTab'
import { ProjectSettingsTab } from '@/components/projects/ProjectSettingsTab'
import { ProjectStatusBadge } from '@/components/projects/ProjectStatusBadge'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Spinner } from '@/components/ui/Spinner'
import { Tabs } from '@/components/ui/Tabs'
import type { TabItem } from '@/components/ui/Tabs'
import { useIsAdmin } from '@/hooks/useAuth'
import { formatDate } from '@/lib/format'
import { projectRoleLabel } from '@/lib/labels'
import { getProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'

export function ProjectDetailPage() {
  const id = Number(useParams().id)
  const isAdmin = useIsAdmin()
  const [params, setParams] = useSearchParams()
  const query = useQuery({ queryKey: qk.project(id), queryFn: () => projectsApi.get(id) })

  if (query.isLoading) return <Spinner />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />

  const project = query.data!
  const permissions = getProjectPermissions(isAdmin, project.myRole)

  const tabs: TabItem[] = [{ id: 'board', label: 'Board' }]
  if (permissions.canSeeReports) tabs.push({ id: 'overview', label: 'Overview' })
  tabs.push({ id: 'members', label: 'Members' })
  if (permissions.canSeeReports) tabs.push({ id: 'requests', label: 'Requests' })
  if (permissions.canSeeReports) tabs.push({ id: 'activity', label: 'Activity' })
  if (permissions.canManageMembers) tabs.push({ id: 'settings', label: 'Settings' })

  const requested = params.get('tab') ?? 'board'
  const active = tabs.some((t) => t.id === requested) ? requested : 'board'
  const roleNote = project.myRole
    ? `You are ${project.myRole === 'Employee' ? 'an' : 'the'} ${projectRoleLabel[project.myRole]}`
    : isAdmin
      ? 'Viewing as administrator'
      : null

  return (
    <>
      <div className="mb-3">
        <Link to="/projects" className="text-[12px] text-ink-faint hover:text-brand">← Projects</Link>
        <div className="mt-1 flex flex-wrap items-center gap-x-2.5 gap-y-1.5">
          <h1 className="truncate">{project.name}</h1>
          <ProjectStatusBadge status={project.status} />
          <span className="text-[12px] text-ink-faint">
            {formatDate(project.startDate)} to {project.endDate ? formatDate(project.endDate) : 'no end date'}
          </span>
          {roleNote && <span className="pill bg-brand-soft text-brand-strong"><i aria-hidden style={{ background: 'var(--color-brand)' }} />{roleNote}</span>}
        </div>
        {project.description && <p className="mt-1 max-w-3xl text-[12.5px] text-ink-soft">{project.description}</p>}
      </div>

      <div className="mb-3.5">
        <Tabs items={tabs} active={active} onChange={(tab) => setParams({ tab }, { replace: true })} />
      </div>

      {active === 'board' && <ProjectBoardTab project={project} permissions={permissions} />}
      {active === 'overview' && <ProjectDashboardTab projectId={project.id} />}
      {active === 'members' && <ProjectMembersTab project={project} permissions={permissions} isAdmin={isAdmin} />}
      {active === 'requests' && <ProjectRequestsTab project={project} permissions={permissions} isAdmin={isAdmin} />}
      {active === 'activity' && <ProjectActivityTab projectId={project.id} />}
      {active === 'settings' && <ProjectSettingsTab project={project} permissions={permissions} isAdmin={isAdmin} />}
    </>
  )
}
