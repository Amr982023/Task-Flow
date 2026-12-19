import { useQuery } from '@tanstack/react-query'
import { ArrowUpRight } from 'lucide-react'
import { Link } from 'react-router-dom'
import { dashboardsApi } from '@/api/dashboards'
import { AssigneeStack } from '@/components/tasks/AssigneeList'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { FlowStrip } from '@/components/ui/FlowStrip'
import { KpiTile } from '@/components/ui/Kpi'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { formatDate } from '@/lib/format'
import { priorityLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'

const countOf = (counts: { status: string; count: number }[], status: string) => counts.find((c) => c.status === status)?.count ?? 0

export function ProjectDashboardTab({ projectId }: { projectId: number }) {
  const query = useQuery({ queryKey: qk.projectDashboard(projectId), queryFn: () => dashboardsApi.project(projectId) })

  if (query.isLoading) return <Spinner />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />
  const d = query.data!
  const countable = d.progress.totalTasks - d.progress.cancelledTasks
  const inFlight = countOf(d.statusCounts, 'Assigned') + countOf(d.statusCounts, 'InProgress')
  const peakLoad = Math.max(1, ...d.teamPerformance.map((t) => t.openTasks))

  return (
    <div className="flex flex-col gap-4">
      <div className="grid gap-2.5 sm:grid-cols-2 xl:grid-cols-4">
        <KpiTile label="Tasks in project" value={countable} note={`${d.progress.completedTasks} completed · ${d.progress.progressPercent}% done`} tone="brand" />
        <KpiTile label="In flight" value={inFlight} note="Assigned or being worked on" tone="progress" />
        <KpiTile label="Awaiting review" value={d.awaitingReview.length} note="Needs a Team Leader" tone="review" />
        <KpiTile label="Overdue" value={d.overdueTasks} note={d.overdueTasks === 0 ? 'Nothing is late' : 'Past their due date'} tone="danger" />
      </div>

      <FlowStrip counts={d.statusCounts} to={`/projects/${projectId}?tab=board`} />

      <div className="grid items-start gap-4 xl:grid-cols-[1.65fr_1fr]">
        <Section
          title="Needs a decision"
          description="Submitted tasks waiting for a Team Leader. Only a Team Leader can approve, and approving completes the task."
          actions={<Link to={`/projects/${projectId}?tab=board`} className="text-[12px] font-medium text-brand hover:underline">Open the board</Link>}
          flush
        >
          {d.awaitingReview.length === 0 ? (
            <p className="px-4 py-3.5 text-[12.5px] text-ink-faint">Nothing is waiting for review.</p>
          ) : (
            <ul className="divide-y divide-line-soft">
              {d.awaitingReview.map((t) => (
                <li key={t.id}>
                  <Link to={`/tasks/${t.id}`} className="flex items-center gap-3 px-4 py-2.5 hover:bg-[#fbfbfd]">
                    <div className="min-w-0 flex-1">
                      <p className="truncate text-[12.5px] font-medium text-ink">{t.title}</p>
                      <p className="text-[11px] text-ink-faint">
                        TF-{t.id} · due {formatDate(t.dueDate)}
                        {t.isOverdue && <span className="font-medium text-danger"> · overdue</span>}
                      </p>
                    </div>
                    <AssigneeStack assignees={t.assignees} max={2} />
                    <ArrowUpRight className="h-3.5 w-3.5 shrink-0 text-ink-faint" aria-hidden />
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </Section>

        <div className="flex flex-col gap-4">
          <Section title="Review decisions" description="This project, all reviewers.">
            <div className="flex items-end gap-5">
              <div>
                <p className="num text-[22px] font-semibold leading-none text-ok-ink">{d.approvedReviews}</p>
                <p className="mt-1 text-[11px] text-ink-faint">Approved</p>
              </div>
              <div>
                <p className="num text-[22px] font-semibold leading-none text-danger">{d.rejectedReviews}</p>
                <p className="mt-1 text-[11px] text-ink-faint">Rejected</p>
              </div>
              <div className="ml-auto text-right">
                <p className="num text-[22px] font-semibold leading-none text-ink">{d.progress.progressPercent}%</p>
                <p className="mt-1 text-[11px] text-ink-faint">Complete</p>
              </div>
            </div>
          </Section>

          <Section title="By priority" flush>
            <ul className="divide-y divide-line-soft text-[12.5px]">
              {d.priorityCounts.map((p) => (
                <li key={p.priority} className="flex items-center justify-between px-4 py-2">
                  <span className="text-ink-soft">{priorityLabel[p.priority]}</span>
                  <span className="num font-semibold">{p.count}</span>
                </li>
              ))}
            </ul>
          </Section>
        </div>
      </div>

      <Section title="Who is loaded" description="Open tasks per person. A task counts for everyone assigned to it." flush>
        {d.teamPerformance.length === 0 ? (
          <div className="px-4 py-3.5"><EmptyState title="No assignments yet" description="People show up here once tasks are assigned." /></div>
        ) : (
          <ul className="divide-y divide-line-soft">
            {d.teamPerformance.map((t) => (
              <li key={t.userId} className="flex items-center gap-3 px-4 py-2.5">
                <span className="w-40 shrink-0 truncate text-[12.5px] text-ink">{t.fullName}</span>
                <div className="h-2 min-w-0 flex-1 overflow-hidden rounded-full bg-shell">
                  <div className="h-full rounded-full bg-brand" style={{ width: `${(t.openTasks / peakLoad) * 100}%` }} />
                </div>
                <span className="num w-6 shrink-0 text-right text-[12px] font-semibold">{t.openTasks}</span>
                <span className="w-20 shrink-0 text-right text-[11px] text-ink-faint">{t.completedTasks} done</span>
              </li>
            ))}
          </ul>
        )}
      </Section>

      {d.statusCounts.length > 0 && (
        <p className="text-[11.5px] text-ink-faint">
          Counts include cancelled tasks where they exist: {countOf(d.statusCounts, 'Cancelled')} cancelled in this project.
        </p>
      )}
    </div>
  )
}
