import { useQuery } from '@tanstack/react-query'
import { X } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { tasksApi } from '@/api/tasks'
import { StatusBadge } from '@/components/tasks/StatusBadge'
import { Button } from '@/components/ui/Button'
import { Select } from '@/components/ui/Field'
import { useAction } from '@/hooks/useAction'
import { qk } from '@/lib/queryKeys'
import type { TaskDetails } from '@/types/tasks/TaskDetails'

export function TaskDependencies({ task, canEdit }: { task: TaskDetails; canEdit: boolean }) {
  const [candidate, setCandidate] = useState('')
  const editable = canEdit && (task.status === 'Created' || task.status === 'Assigned')
  const refresh = [['task', task.id]]

  const siblings = useQuery({
    queryKey: qk.projectTasks(task.projectId, { forDependencies: true }),
    queryFn: () => tasksApi.listByProject(task.projectId, { pageSize: 100 }),
    enabled: editable,
  })

  const add = useAction(() => tasksApi.addDependency(task.id, { predecessorTaskId: Number(candidate) }), {
    success: 'Dependency added.', invalidate: refresh, onSuccess: () => setCandidate(''),
  })
  const remove = useAction((predecessorId: number) => tasksApi.removeDependency(task.id, predecessorId), { success: 'Dependency removed.', invalidate: refresh })

  const taken = new Set([task.id, ...task.predecessors.map((p) => p.taskId)])
  const options = (siblings.data?.items ?? []).filter((t) => !taken.has(t.id))

  return (
    <div>
      {task.predecessors.length === 0 ? (
        <p className="text-sm text-ink-faint">This task can start at any time.</p>
      ) : (
        <>
          <p className="mb-2 text-sm text-ink-soft">It cannot start until these are completed:</p>
          <ul className="divide-y divide-line-soft">
            {task.predecessors.map((p) => (
              <li key={p.taskId} className="flex items-center gap-3 py-2">
                <Link to={`/tasks/${p.taskId}`} className="min-w-0 flex-1 truncate text-sm font-medium hover:text-brand hover:underline">{p.title}</Link>
                <StatusBadge status={p.status} />
                {editable && <button aria-label={`Remove dependency on ${p.title}`} onClick={() => remove.mutate(p.taskId)} className="text-ink-faint hover:text-danger"><X className="h-4 w-4" /></button>}
              </li>
            ))}
          </ul>
        </>
      )}

      {task.dependents.length > 0 && (
        <p className="mt-3 text-[13px] text-ink-faint">
          Waiting for this task: {task.dependents.map((d, i) => (
            <span key={d.taskId}>{i > 0 && ', '}<Link to={`/tasks/${d.taskId}`} className="text-brand hover:underline">{d.title}</Link></span>
          ))}
        </p>
      )}

      {editable && (
        <div className="mt-3 flex gap-2">
          <Select className="max-w-xs" value={candidate} onChange={(e) => setCandidate(e.target.value)} aria-label="Add a task this one depends on">
            <option value="">Depends on…</option>
            {options.map((t) => <option key={t.id} value={t.id}>{t.title}</option>)}
          </Select>
          <Button variant="secondary" disabled={!candidate} loading={add.isPending} onClick={() => add.mutate()}>Add</Button>
        </div>
      )}
    </div>
  )
}
