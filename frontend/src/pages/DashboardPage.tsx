import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { dashboardsApi } from '@/api/dashboards'
import { projectsApi } from '@/api/projects'
import { TaskBoard } from '@/components/board/TaskBoard'
import { ProjectStatusBadge } from '@/components/projects/ProjectStatusBadge'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { FlowStrip } from '@/components/ui/FlowStrip'
import { KpiTile } from '@/components/ui/Kpi'
import { PageHeader } from '@/components/ui/PageHeader'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { useCurrentUser, useIsAdmin } from '@/hooks/useAuth'
import { formatRelative } from '@/lib/format'
import { activityActionLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'
import type { StatusCount } from '@/types/dashboards/StatusCount'

const countOf = (counts: StatusCount[], status: ProjectTaskStatus) => counts.find((c) => c.status === status)?.count ?? 0

function greeting(): string {
  const hour = new Date().getHours()
  return hour < 12 ? 'Good morning' : hour < 18 ? 'Good afternoon' : 'Good evening'
}

export function DashboardPage() {
  const user = useCurrentUser()
  const isAdmin = useIsAdmin()
  const firstName = user?.fullName.split(' ')[0] ?? ''

  return (
    <>
      <PageHeader
        title={`${greeting()}, ${firstName}`}
        description={isAdmin ? 'Every project, and where the work is sitting right now.' : 'What is on your plate, and where your projects stand.'}
      />
      {isAdmin ? <AdminOverview /> : <PersonalOverview />}
    </>
  )
}

function AdminOverview() {
  const query = useQuery({ queryKey: qk.adminDashboard, queryFn: dashboardsApi.admin })

  if (query.isLoading) return <Spinner />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />
  const d = query.data!

  const inFlight = countOf(d.taskStatusCounts, 'Assigned') + countOf(d.taskStatusCounts, 'InProgress')

  return (
    <div className="flex flex-col gap-4">
      <div className="grid gap-2.5 sm:grid-cols-2 xl:grid-cols-4">
        <KpiTile label="Active projects" value={d.activeProjects} note={`${d.totalProjects} in total`} tone="brand" to="/projects" />
        <KpiTile label="In flight" value={inFlight} note="Assigned or being worked on" tone="progress" />
        <KpiTile label="Awaiting review" value={countOf(d.taskStatusCounts, 'UnderReview')} note="Waiting for a Team Leader" tone="review" />
        <KpiTile label="Overdue" value={d.overdueTasks} note={d.overdueTasks === 0 ? 'Nothing is late' : 'Past their due date'} tone="danger" />
      </div>

      <div className="grid items-start gap-4 xl:grid-cols-[1.65fr_1fr]">
        <FlowStrip counts={d.taskStatusCounts} />

        <Section title="Company">
          <dl className="grid grid-cols-2 gap-y-2 text-[12.5px]">
            <dt className="text-ink-soft">Active projects</dt><dd className="num text-right font-semibold">{d.activeProjects}</dd>
            <dt className="text-ink-soft">Completed projects</dt><dd className="num text-right font-semibold">{d.completedProjects}</dd>
            <dt className="text-ink-soft">Archived projects</dt><dd className="num text-right font-semibold">{d.archivedProjects}</dd>
            <dt className="text-ink-soft">Active users</dt><dd className="num text-right font-semibold">{d.activeUsers} <span className="text-ink-faint">of {d.totalUsers}</span></dd>
          </dl>
        </Section>
      </div>

      <div className="grid items-start gap-4 xl:grid-cols-[1.65fr_1fr]">
        <Section title="Projects" description="Progress counts completed tasks against everything that was not cancelled." flush>
          {d.projectProgress.length === 0 ? (
            <div className="px-4 py-3.5"><EmptyState title="No projects yet" description="Create the first project from the Projects page." /></div>
          ) : (
            <ul className="divide-y divide-line-soft">
              {d.projectProgress.map((p) => {
                const countable = p.totalTasks - p.cancelledTasks
                return (
                  <li key={p.projectId} className="px-4 py-2.5">
                    <div className="flex items-baseline justify-between gap-3">
                      <Link to={`/projects/${p.projectId}`} className="truncate text-[12.5px] font-medium text-ink hover:text-brand hover:underline">{p.projectName}</Link>
                      <span className="num shrink-0 text-[12px] font-semibold text-ink-soft">{p.progressPercent}%</span>
                    </div>
                    <div className="mt-1.5 h-1.5 overflow-hidden rounded-full bg-shell">
                      <div className="h-full rounded-full bg-st-done" style={{ width: `${p.progressPercent}%` }} />
                    </div>
                    <p className="mt-1 text-[11px] text-ink-faint">
                      {p.completedTasks} of {countable} tasks completed
                      {p.overdueTasks > 0 && <span className="font-medium text-danger"> · {p.overdueTasks} overdue</span>}
                    </p>
                  </li>
                )
              })}
            </ul>
          )}
        </Section>

        <Section title="Recent activity" actions={<Link to="/activity" className="text-[12px] font-medium text-brand hover:underline">See all</Link>} flush>
          {d.recentActivity.length === 0 ? (
            <p className="px-4 py-3.5 text-[12.5px] text-ink-faint">Nothing has happened yet.</p>
          ) : (
            <ul className="divide-y divide-line-soft">
              {d.recentActivity.map((a) => (
                <li key={a.id} className="px-4 py-2.5 text-[12.5px]">
                  <p className="truncate"><span className="font-medium text-ink">{a.actorName}</span> <span className="text-ink-soft">{activityActionLabel[a.action].toLowerCase()}</span></p>
                  <p className="text-[11px] text-ink-faint">{formatRelative(a.createdAt)}</p>
                </li>
              ))}
            </ul>
          )}
        </Section>
      </div>
    </div>
  )
}

function PersonalOverview() {
  const mine = useQuery({ queryKey: qk.myDashboard, queryFn: dashboardsApi.mine })
  const projects = useQuery({ queryKey: qk.projects({ pageSize: 6 }), queryFn: () => projectsApi.list({ pageSize: 6 }) })

  if (mine.isLoading) return <Spinner />
  if (mine.isError) return <ErrorNotice error={mine.error} onRetry={() => mine.refetch()} />
  const d = mine.data!

  const total = d.statusCounts.reduce((sum, c) => sum + c.count, 0)
  const open = total - countOf(d.statusCounts, 'Completed') - countOf(d.statusCounts, 'Cancelled')

  return (
    <div className="flex flex-col gap-4">
      <div className="grid gap-2.5 sm:grid-cols-2 xl:grid-cols-4">
        <KpiTile label="My open tasks" value={open} note="Everything not completed or cancelled" tone="brand" to="/my-tasks" />
        <KpiTile label="In review" value={countOf(d.statusCounts, 'UnderReview')} note="Waiting for a Team Leader" tone="review" />
        <KpiTile label="Overdue" value={d.overdueTasks} note={d.overdueTasks === 0 ? 'Nothing is late' : 'Past their due date'} tone="danger" />
        <KpiTile label="Unread" value={d.unreadNotifications} note="Notifications waiting for you" tone="created" to="/notifications" />
      </div>

      <div className="grid items-start gap-4 xl:grid-cols-[1.65fr_1fr]">
        <FlowStrip counts={d.statusCounts} to="/my-tasks" title="Where my work sits" description="Your tasks by lifecycle state." />

        <Section title="Your projects" actions={<Link to="/projects" className="text-[12px] font-medium text-brand hover:underline">All projects</Link>} flush>
          {projects.isLoading && <Spinner />}
          {projects.data && projects.data.items.length === 0 && (
            <p className="px-4 py-3.5 text-[12.5px] text-ink-faint">You are not a member of any project yet. An administrator or Project Manager adds you.</p>
          )}
          <ul className="divide-y divide-line-soft">
            {projects.data?.items.map((p) => (
              <li key={p.id} className="flex items-center justify-between gap-3 px-4 py-2.5">
                <div className="min-w-0">
                  <Link to={`/projects/${p.id}`} className="block truncate text-[12.5px] font-medium text-ink hover:text-brand hover:underline">{p.name}</Link>
                  <p className="truncate text-[11px] text-ink-faint">{p.projectManagerName ? `Managed by ${p.projectManagerName}` : 'No Project Manager yet'}</p>
                </div>
                <ProjectStatusBadge status={p.status} />
              </li>
            ))}
          </ul>
        </Section>
      </div>

      <Section title="My work" description="Tasks assigned to you, by state." actions={<Link to="/my-tasks" className="text-[12px] font-medium text-brand hover:underline">All my tasks</Link>}>
        {d.upcomingTasks.length === 0 ? (
          <EmptyState title="No tasks assigned to you" description="When a Team Leader or Project Manager assigns you a task it shows up here." />
        ) : (
          <TaskBoard tasks={d.upcomingTasks} showProject initialVisible={4} />
        )}
      </Section>
    </div>
  )
}
