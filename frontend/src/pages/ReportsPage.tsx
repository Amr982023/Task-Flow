import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { reportsApi } from '@/api/dashboards'
import { projectsApi } from '@/api/projects'
import { TaskTable } from '@/components/tasks/TaskTable'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Field, Select, TextInput } from '@/components/ui/Field'
import { FlowStrip } from '@/components/ui/FlowStrip'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { priorityLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'

export function ReportsPage() {
  const [projectId, setProjectId] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [overduePage, setOverduePage] = useState(1)

  const projects = useQuery({ queryKey: qk.projects({ pageSize: 100, all: true }), queryFn: () => projectsApi.list({ pageSize: 100 }) })

  const scope = { projectId: projectId ? Number(projectId) : undefined }
  const dated = { ...scope, from: from ? new Date(from).toISOString() : undefined, to: to ? new Date(`${to}T23:59:59`).toISOString() : undefined }

  const progress = useQuery({ queryKey: qk.report('progress', scope), queryFn: () => reportsApi.projectProgress(scope) })
  const status = useQuery({ queryKey: qk.report('status', scope), queryFn: () => reportsApi.taskStatus(scope) })
  const priority = useQuery({ queryKey: qk.report('priority', scope), queryFn: () => reportsApi.taskPriority(scope) })
  const completion = useQuery({ queryKey: qk.report('completion', dated), queryFn: () => reportsApi.employeeCompletion(dated) })
  const overdue = useQuery({ queryKey: qk.report('overdue', { ...scope, overduePage }), queryFn: () => reportsApi.overdueTasks({ ...scope, pageNumber: overduePage, pageSize: 10 }) })

  const failed = [progress, status, priority, completion, overdue].find((q) => q.isError)
  const peakPriority = Math.max(1, ...(priority.data?.map((p) => p.count) ?? [1]))

  return (
    <>
      <PageHeader title="Reports" description="System-wide figures, or narrowed to one project." />

      <Section className="mb-3">
        <div className="flex flex-wrap items-end gap-3">
          <Field label="Project" className="w-64">
            <Select value={projectId} onChange={(e) => { setProjectId(e.target.value); setOverduePage(1) }}>
              <option value="">All projects</option>
              {projects.data?.items.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
            </Select>
          </Field>
          <Field label="Completed from"><TextInput type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
          <Field label="Completed to"><TextInput type="date" value={to} onChange={(e) => setTo(e.target.value)} /></Field>
        </div>
      </Section>

      {failed && <div className="mb-3"><ErrorNotice error={failed.error} /></div>}

      <div className="grid gap-4 xl:grid-cols-2">
        <div className="xl:col-span-2">
          {status.data && <FlowStrip counts={status.data} title="Task status" description="Every task in scope, by lifecycle state." />}
          {status.isLoading && <Spinner />}
        </div>

        <Section title="Project progress" description="Completed tasks against everything that was not cancelled." flush>
          {progress.isLoading && <Spinner />}
          <ul className="divide-y divide-line-soft">
            {progress.data?.map((p) => (
              <li key={p.projectId} className="px-4 py-2.5">
                <div className="flex items-baseline justify-between gap-3 text-[12.5px]">
                  <Link to={`/projects/${p.projectId}`} className="truncate font-medium text-ink hover:text-brand hover:underline">{p.projectName}</Link>
                  <span className="num shrink-0 font-semibold text-ink-soft">
                    {p.completedTasks}/{p.totalTasks - p.cancelledTasks} · {p.progressPercent}%
                  </span>
                </div>
                <div className="mt-1.5 h-1.5 overflow-hidden rounded-full bg-shell">
                  <div className="h-full rounded-full bg-st-done" style={{ width: `${p.progressPercent}%` }} />
                </div>
                {p.overdueTasks > 0 && <p className="mt-1 text-[11px] font-medium text-danger">{p.overdueTasks} overdue</p>}
              </li>
            ))}
            {progress.data?.length === 0 && <li className="px-4 py-3.5 text-[12.5px] text-ink-faint">No projects in scope.</li>}
          </ul>
        </Section>

        <Section title="Task priority" description="How much of the work is urgent." flush>
          <ul className="divide-y divide-line-soft">
            {priority.data?.map((p) => (
              <li key={p.priority} className="flex items-center gap-3 px-4 py-2.5">
                <span className="w-20 shrink-0 text-[12.5px] text-ink-soft">{priorityLabel[p.priority]}</span>
                <div className="h-2 min-w-0 flex-1 overflow-hidden rounded-full bg-shell">
                  <div className="h-full rounded-full bg-brand" style={{ width: `${(p.count / peakPriority) * 100}%` }} />
                </div>
                <span className="num w-6 text-right text-[12px] font-semibold">{p.count}</span>
              </li>
            ))}
          </ul>
        </Section>

        <Section title="Employee task completion" description="Completed inside the chosen dates, and what each person still has open." flush>
          {completion.data && completion.data.length === 0 && <p className="px-4 py-3.5 text-[12.5px] text-ink-faint">No assignments to report.</p>}
          {completion.data && completion.data.length > 0 && (
            <table className="w-full text-[12.5px]">
              <thead>
                <tr className="border-b border-line-soft text-left text-[11px] font-semibold uppercase tracking-[0.05em] text-ink-faint">
                  <th className="px-4 py-2 font-semibold">Employee</th>
                  <th className="py-2 text-right font-semibold">Completed</th>
                  <th className="px-4 py-2 text-right font-semibold">Open</th>
                </tr>
              </thead>
              <tbody>
                {completion.data.map((e) => (
                  <tr key={e.userId} className="border-b border-line-soft last:border-0">
                    <td className="px-4 py-2">{e.fullName}</td>
                    <td className="num py-2 text-right">{e.completedTasks}</td>
                    <td className="num px-4 py-2 text-right">{e.openTasks}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Section>

        <Section title="Overdue tasks" description="The oldest late work first." flush>
          {overdue.isLoading && <Spinner />}
          {overdue.data && (overdue.data.items.length === 0 ? (
            <p className="px-4 py-3.5 text-[12.5px] text-ink-faint">Nothing is overdue.</p>
          ) : (
            <div className="px-4 py-2">
              <TaskTable tasks={overdue.data.items} showProject />
              <Pagination page={overdue.data} onChange={setOverduePage} />
            </div>
          ))}
        </Section>
      </div>
    </>
  )
}
