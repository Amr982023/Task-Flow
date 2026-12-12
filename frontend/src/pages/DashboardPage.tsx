import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { dashboardsApi } from '@/api/dashboards'
import { projectsApi } from '@/api/projects'
import { TaskTable } from '@/components/tasks/TaskTable'
import { StatusBar } from '@/components/tasks/StatusBar'
import { ProjectStatusBadge } from '@/components/projects/ProjectStatusBadge'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { PageHeader } from '@/components/ui/PageHeader'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { useCurrentUser, useIsAdmin } from '@/hooks/useAuth'
import { activityActionLabel } from '@/lib/labels'
import { formatRelative } from '@/lib/format'
import { qk } from '@/lib/queryKeys'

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
        description={isAdmin ? 'The state of every project in the company.' : 'What is on your plate and where your projects stand.'}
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

  return (
    <div className="grid gap-x-12 lg:grid-cols-[1.6fr_1fr]">
      <div className="divide-y divide-line">
        <Section title="Work across all projects" description={`${d.overdueTasks} overdue ${d.overdueTasks === 1 ? 'task' : 'tasks'} right now.`}>
          <StatusBar counts={d.taskStatusCounts} height={12} legend />
        </Section>

        <Section title="Projects">
          {d.projectProgress.length === 0 ? (
            <EmptyState title="No projects yet" description="Create the first project from the Projects page." />
          ) : (
            <ul className="divide-y divide-line-soft">
              {d.projectProgress.map((p) => (
                <li key={p.projectId} className="py-3">
                  <div className="flex items-baseline justify-between gap-3">
                    <Link to={`/projects/${p.projectId}`} className="truncate font-medium hover:text-brand hover:underline">{p.projectName}</Link>
                    <span className="shrink-0 text-[13px] tabular-nums text-ink-soft">{p.progressPercent}%</span>
                  </div>
                  <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-line-soft">
                    <div className="h-full rounded-full bg-st-done" style={{ width: `${p.progressPercent}%` }} />
                  </div>
                  <p className="mt-1.5 text-[13px] text-ink-soft">
                    {p.completedTasks} of {p.totalTasks - p.cancelledTasks} tasks completed
                    {p.overdueTasks > 0 && <span className="font-medium text-danger">, {p.overdueTasks} overdue</span>}
                  </p>
                </li>
              ))}
            </ul>
          )}
        </Section>
      </div>

      <div className="divide-y divide-line">
        <Section title="Company">
          <dl className="grid grid-cols-2 gap-y-3 text-sm">
            <dt className="text-ink-soft">Active projects</dt><dd className="text-right font-medium tabular-nums">{d.activeProjects}</dd>
            <dt className="text-ink-soft">Completed projects</dt><dd className="text-right font-medium tabular-nums">{d.completedProjects}</dd>
            <dt className="text-ink-soft">Archived projects</dt><dd className="text-right font-medium tabular-nums">{d.archivedProjects}</dd>
            <dt className="text-ink-soft">Active users</dt><dd className="text-right font-medium tabular-nums">{d.activeUsers} of {d.totalUsers}</dd>
          </dl>
        </Section>

        <Section title="Recent activity" actions={<Link to="/activity" className="text-sm text-brand hover:underline">See all</Link>}>
          {d.recentActivity.length === 0 ? (
            <p className="text-sm text-ink-faint">Nothing has happened yet.</p>
          ) : (
            <ul className="space-y-3">
              {d.recentActivity.map((a) => (
                <li key={a.id} className="text-sm">
                  <p><span className="font-medium">{a.actorName}</span> <span className="text-ink-soft">{activityActionLabel[a.action].toLowerCase()}</span></p>
                  <p className="text-[13px] text-ink-faint">{formatRelative(a.createdAt)}</p>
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

  return (
    <div className="grid gap-x-12 lg:grid-cols-[1.6fr_1fr]">
      <div className="divide-y divide-line">
        <Section
          title="My work"
          description={mine.data ? `${mine.data.overdueTasks} overdue, ${mine.data.unreadNotifications} unread notifications.` : undefined}
          actions={<Link to="/my-tasks" className="text-sm text-brand hover:underline">All my tasks</Link>}
        >
          {mine.isLoading && <Spinner />}
          {mine.isError && <ErrorNotice error={mine.error} onRetry={() => mine.refetch()} />}
          {mine.data && (
            <>
              <StatusBar counts={mine.data.statusCounts} height={12} legend />
              <div className="mt-6">
                {mine.data.upcomingTasks.length === 0 ? (
                  <EmptyState title="No tasks assigned to you" description="When someone assigns you a task it shows up here." />
                ) : (
                  <TaskTable tasks={mine.data.upcomingTasks} showProject />
                )}
              </div>
            </>
          )}
        </Section>
      </div>

      <div>
        <Section title="Your projects" actions={<Link to="/projects" className="text-sm text-brand hover:underline">All projects</Link>}>
          {projects.isLoading && <Spinner />}
          {projects.data && projects.data.items.length === 0 && (
            <p className="text-sm text-ink-faint">You are not a member of any project yet. An administrator or Project Manager adds you.</p>
          )}
          <ul className="divide-y divide-line-soft">
            {projects.data?.items.map((p) => (
              <li key={p.id} className="flex items-center justify-between gap-3 py-3">
                <div className="min-w-0">
                  <Link to={`/projects/${p.id}`} className="block truncate font-medium hover:text-brand hover:underline">{p.name}</Link>
                  <p className="text-[13px] text-ink-faint">{p.projectManagerName ? `Managed by ${p.projectManagerName}` : 'No Project Manager yet'}</p>
                </div>
                <ProjectStatusBadge status={p.status} />
              </li>
            ))}
          </ul>
        </Section>
      </div>
    </div>
  )
}
