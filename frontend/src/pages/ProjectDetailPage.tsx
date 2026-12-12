import { useQuery } from '@tanstack/react-query'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { ProjectActivityTab } from '@/components/projects/ProjectActivityTab'
import { ProjectDashboardTab } from '@/components/projects/ProjectDashboardTab'
import { ProjectMembersTab } from '@/components/projects/ProjectMembersTab'
import { ProjectRequestsTab } from '@/components/projects/ProjectRequestsTab'
import { ProjectSettingsTab } from '@/components/projects/ProjectSettingsTab'
import { ProjectStatusBadge } from '@/components/projects/ProjectStatusBadge'
import { ProjectTasksTab } from '@/components/projects/ProjectTasksTab'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { PageHeader } from '@/components/ui/PageHeader'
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

  const tabs: TabItem[] = [{ id: 'tasks', label: 'Tasks' }]
  if (permissions.canSeeReports) tabs.push({ id: 'dashboard', label: 'Dashboard' })
  tabs.push({ id: 'members', label: 'Members' })
  if (permissions.canSeeReports) tabs.push({ id: 'requests', label: 'Requests' })
  if (permissions.canSeeReports) tabs.push({ id: 'activity', label: 'Activity' })
  if (permissions.canManageMembers) tabs.push({ id: 'settings', label: 'Settings' })

  const requested = params.get('tab') ?? 'tasks'
  const active = tabs.some((t) => t.id === requested) ? requested : 'tasks'

  return (
    <>
      <PageHeader
        breadcrumb={<Link to="/projects" className="hover:text-brand hover:underline">Projects</Link>}
        title={project.name}
        description={project.description ?? undefined}
        actions={<ProjectStatusBadge status={project.status} />}
      />

      <p className="-mt-3 mb-5 text-sm text-ink-soft">
        {formatDate(project.startDate)} to {project.endDate ? formatDate(project.endDate) : 'no end date'}
        {project.myRole ? ` · You are ${projectRoleLabel[project.myRole].toLowerCase() === 'employee' ? 'an' : 'the'} ${projectRoleLabel[project.myRole]}` : isAdmin ? ' · Viewing as administrator' : ''}
      </p>

      <Tabs items={tabs} active={active} onChange={(tab) => setParams({ tab }, { replace: true })} />

      {active === 'tasks' && <ProjectTasksTab project={project} permissions={permissions} />}
      {active === 'dashboard' && <ProjectDashboardTab projectId={project.id} />}
      {active === 'members' && <ProjectMembersTab project={project} permissions={permissions} isAdmin={isAdmin} />}
      {active === 'requests' && <ProjectRequestsTab project={project} permissions={permissions} isAdmin={isAdmin} />}
      {active === 'activity' && <ProjectActivityTab projectId={project.id} />}
      {active === 'settings' && <ProjectSettingsTab project={project} permissions={permissions} isAdmin={isAdmin} />}
    </>
  )
}
