import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { reportsApi } from '@/api/dashboards'
import { projectsApi } from '@/api/projects'
import { StatusBar } from '@/components/tasks/StatusBar'
import { TaskTable } from '@/components/tasks/TaskTable'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Field, Select, TextInput } from '@/components/ui/Field'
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

  return (
    <>
      <PageHeader title="Reports" description="System-wide figures, or narrowed to one project." />

      <div className="mb-2 flex flex-wrap items-end gap-4">
        <Field label="Project" className="w-64">
          <Select value={projectId} onChange={(e) => { setProjectId(e.target.value); setOverduePage(1) }}>
            <option value="">All projects</option>
            {projects.data?.items.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </Select>
        </Field>
        <Field label="Completed from"><TextInput type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
        <Field label="Completed to"><TextInput type="date" value={to} onChange={(e) => setTo(e.target.value)} /></Field>
      </div>

      {failed && <ErrorNotice error={failed.error} />}

      <div className="divide-y divide-line">
        <Section title="Project progress">
          {progress.isLoading ? <Spinner /> : (
            <ul className="divide-y divide-line-soft">
              {progress.data?.map((p) => (
                <li key={p.projectId} className="py-3">
                  <div className="flex justify-between gap-3 text-sm">
                    <Link to={`/projects/${p.projectId}`} className="font-medium hover:text-brand hover:underline">{p.projectName}</Link>
                    <span className="tabular-nums text-ink-soft">{p.completedTasks}/{p.totalTasks - p.cancelledTasks} · {p.progressPercent}%{p.overdueTasks > 0 && <span className="text-danger"> · {p.overdueTasks} overdue</span>}</span>
                  </div>
                  <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-line-soft"><div className="h-full rounded-full bg-st-done" style={{ width: `${p.progressPercent}%` }} /></div>
                </li>
              ))}
            </ul>
          )}
        </Section>

        <div className="grid gap-x-12 lg:grid-cols-2">
          <Section title="Task status">{status.data ? <StatusBar counts={status.data} height={12} legend /> : <Spinner />}</Section>
          <Section title="Task priority">
            <ul className="divide-y divide-line-soft text-sm">
              {priority.data?.map((p) => <li key={p.priority} className="flex justify-between py-2"><span>{priorityLabel[p.priority]}</span><span className="tabular-nums">{p.count}</span></li>)}
            </ul>
          </Section>
        </div>

        <Section title="Employee task completion" description="Completed tasks inside the chosen dates, and the tasks each person still has open.">
          {completion.data && completion.data.length === 0 && <p className="text-sm text-ink-faint">No assignments to report.</p>}
          {completion.data && completion.data.length > 0 && (
            <table className="w-full text-sm">
              <thead><tr className="text-left text-[13px] text-ink-faint"><th className="py-1 font-medium">Employee</th><th className="py-1 text-right font-medium">Completed</th><th className="py-1 text-right font-medium">Open</th></tr></thead>
              <tbody>{completion.data.map((e) => <tr key={e.userId} className="border-t border-line-soft"><td className="py-2">{e.fullName}</td><td className="py-2 text-right tabular-nums">{e.completedTasks}</td><td className="py-2 text-right tabular-nums">{e.openTasks}</td></tr>)}</tbody>
            </table>
          )}
        </Section>

        <Section title="Overdue tasks">
          {overdue.data && (overdue.data.items.length === 0 ? <p className="text-sm text-ink-faint">Nothing is overdue.</p> : (
            <>
              <TaskTable tasks={overdue.data.items} showProject />
              <Pagination page={overdue.data} onChange={setOverduePage} />
            </>
          ))}
        </Section>
      </div>
    </>
  )
}
