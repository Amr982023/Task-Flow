import { useQuery } from '@tanstack/react-query'
import { dashboardsApi } from '@/api/dashboards'
import { StatusBar } from '@/components/tasks/StatusBar'
import { TaskTable } from '@/components/tasks/TaskTable'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { priorityLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'

export function ProjectDashboardTab({ projectId }: { projectId: number }) {
  const query = useQuery({ queryKey: qk.projectDashboard(projectId), queryFn: () => dashboardsApi.project(projectId) })

  if (query.isLoading) return <Spinner />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />
  const d = query.data!
  const countable = d.progress.totalTasks - d.progress.cancelledTasks

  return (
    <div className="divide-y divide-line">
      <Section
        title="Progress"
        description={countable === 0 ? 'No tasks yet.' : `${d.progress.completedTasks} of ${countable} tasks completed (${d.progress.progressPercent}%).`}
      >
        <StatusBar counts={d.statusCounts} height={14} legend />
        <p className="mt-4 text-sm text-ink-soft">
          <span className={d.overdueTasks > 0 ? 'font-medium text-danger' : ''}>{d.overdueTasks} overdue</span>
          {' · '}{d.approvedReviews} approved and {d.rejectedReviews} rejected in review
        </p>
      </Section>

      <Section title="Awaiting review" description="Submitted tasks that need a Team Leader's decision.">
        {d.awaitingReview.length === 0 ? <p className="text-sm text-ink-faint">Nothing is waiting for review.</p> : <TaskTable tasks={d.awaitingReview} />}
      </Section>

      <div className="grid gap-x-12 lg:grid-cols-2">
        <Section title="By priority">
          <ul className="divide-y divide-line-soft text-sm">
            {d.priorityCounts.map((p) => (
              <li key={p.priority} className="flex justify-between py-2"><span>{priorityLabel[p.priority]}</span><span className="tabular-nums">{p.count}</span></li>
            ))}
          </ul>
        </Section>

        <Section title="Team">
          {d.teamPerformance.length === 0 ? (
            <EmptyState title="No assignments yet" description="Employee results show up once tasks are assigned." />
          ) : (
            <table className="w-full text-sm">
              <thead><tr className="text-left text-[13px] text-ink-faint"><th className="py-1 font-medium">Employee</th><th className="py-1 text-right font-medium">Completed</th><th className="py-1 text-right font-medium">Open</th></tr></thead>
              <tbody>
                {d.teamPerformance.map((e) => (
                  <tr key={e.userId} className="border-t border-line-soft"><td className="py-2">{e.fullName}</td><td className="py-2 text-right tabular-nums">{e.completedTasks}</td><td className="py-2 text-right tabular-nums">{e.openTasks}</td></tr>
                ))}
              </tbody>
            </table>
          )}
        </Section>
      </div>
    </div>
  )
}
