import { useQuery } from '@tanstack/react-query'
import { Check, Pencil, Play, Send, UserPlus, X } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { tasksApi } from '@/api/tasks'
import { AssignTaskModal } from '@/components/tasks/AssignTaskModal'
import { AssigneeStack } from '@/components/tasks/AssigneeList'
import { EditTaskModal } from '@/components/tasks/EditTaskModal'
import { LifecycleStrip } from '@/components/tasks/LifecycleStrip'
import { PriorityBadge } from '@/components/tasks/PriorityBadge'
import { StatusBadge } from '@/components/tasks/StatusBadge'
import { TaskDependencies } from '@/components/tasks/TaskDependencies'
import { TaskDiscussion } from '@/components/tasks/TaskDiscussion'
import { TaskFiles } from '@/components/tasks/TaskFiles'
import { TaskHistoryPanel } from '@/components/tasks/TaskHistoryPanel'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { PageHeader } from '@/components/ui/PageHeader'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { Tabs } from '@/components/ui/Tabs'
import { useAction } from '@/hooks/useAction'
import { useCurrentUser, useIsAdmin } from '@/hooks/useAuth'
import { formatDate, formatDateTime } from '@/lib/format'
import { getProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'

type Dialog = 'reject' | 'rejectAssignment' | 'cancel' | 'delete' | null

export function TaskDetailPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const user = useCurrentUser()
  const isAdmin = useIsAdmin()
  const [tab, setTab] = useState('discussion')
  const [dialog, setDialog] = useState<Dialog>(null)
  const [editing, setEditing] = useState(false)
  const [assigning, setAssigning] = useState(false)

  const taskQuery = useQuery({ queryKey: qk.task(id), queryFn: () => tasksApi.get(id) })
  const task = taskQuery.data
  const projectQuery = useQuery({ queryKey: qk.project(task?.projectId ?? 0), queryFn: () => projectsApi.get(task!.projectId), enabled: !!task })
  const project = projectQuery.data

  const refresh = [['task', id], ['project', task?.projectId ?? 0], ['tasks'], ['dashboard'], ['notifications']]
  const close = () => setDialog(null)

  const start = useAction(() => tasksApi.start(id, task!.rowVersion), { success: 'Task started.', invalidate: refresh })
  const submit = useAction(() => tasksApi.submit(id, task!.rowVersion), { success: 'Submitted for review.', invalidate: refresh })
  const approve = useAction(() => tasksApi.approve(id, task!.rowVersion), { success: 'Task approved and completed.', invalidate: refresh })
  const reject = useAction((reason: string) => tasksApi.reject(id, { reason, rowVersion: task!.rowVersion }), { success: 'Task sent back to the team.', invalidate: refresh, onSuccess: close })
  const rejectAssignment = useAction((reason: string) => tasksApi.rejectAssignment(id, { reason }), { success: 'Your rejection was sent to the Team Leader.', invalidate: [['project', task?.projectId ?? 0]], onSuccess: close })
  const cancel = useAction((reason: string) => tasksApi.cancel(id, { reason, rowVersion: task!.rowVersion }), { success: 'Task cancelled.', invalidate: refresh, onSuccess: close })
  const remove = useAction((reason: string) => tasksApi.remove(id, { reason, rowVersion: task!.rowVersion }), {
    success: 'Task deleted.', invalidate: refresh, onSuccess: () => navigate(`/projects/${task!.projectId}`, { replace: true }),
  })

  if (taskQuery.isLoading || (task && projectQuery.isLoading)) return <Spinner />
  if (taskQuery.isError) return <ErrorNotice error={taskQuery.error} onRetry={() => taskQuery.refetch()} />
  if (!task || !user) return null

  const permissions = getProjectPermissions(isAdmin, project?.myRole)
  const isAssignee = task.assignees.some((a) => a.id === user.id)
  const projectActive = project?.status === 'Active'
  const finished = task.status === 'Completed' || task.status === 'Cancelled'

  const canStart = isAssignee && task.status === 'Assigned'
  const canSubmit = isAssignee && task.status === 'InProgress'
  const canRejectAssignment = isAssignee && (task.status === 'Assigned' || task.status === 'InProgress')
  const canReview = permissions.canReview && task.status === 'UnderReview'
  const canManage = permissions.canManageTasks && !finished
  const canUpload = !finished && (permissions.canManageTasks || (isAssignee && task.status === 'InProgress'))

  return (
    <>
      <PageHeader
        breadcrumb={<><Link to={`/projects/${task.projectId}`} className="hover:text-brand hover:underline">{task.projectName}</Link></>}
        title={task.title}
        actions={
          projectActive && (
            <>
              {canStart && <Button loading={start.isPending} onClick={() => start.mutate()}><Play className="h-4 w-4" aria-hidden /> Start work</Button>}
              {canSubmit && <Button loading={submit.isPending} onClick={() => submit.mutate()}><Send className="h-4 w-4" aria-hidden /> Submit for review</Button>}
              {canReview && <Button loading={approve.isPending} onClick={() => approve.mutate()}><Check className="h-4 w-4" aria-hidden /> Approve</Button>}
              {canReview && <Button variant="secondary" onClick={() => setDialog('reject')}><X className="h-4 w-4" aria-hidden /> Reject</Button>}
              {canRejectAssignment && <Button variant="secondary" onClick={() => setDialog('rejectAssignment')}>Reject my assignment</Button>}
              {canManage && <Button variant="secondary" onClick={() => setAssigning(true)}><UserPlus className="h-4 w-4" aria-hidden /> {task.assignees.length ? 'Reassign' : 'Assign'}</Button>}
              {canManage && <Button variant="secondary" onClick={() => setEditing(true)}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>}
            </>
          )
        }
      />

      <div className="-mt-3 mb-6 flex flex-wrap items-center gap-x-5 gap-y-2">
        <StatusBadge status={task.status} />
        <PriorityBadge priority={task.priority} />
        {task.isOverdue && <span className="rounded-[4px] bg-danger-soft px-2 py-0.5 text-[12px] font-medium text-danger">Overdue</span>}
      </div>

      {project && !projectActive && (
        <p className="mb-5 rounded-control bg-warn-soft px-3 py-2 text-sm text-[#7a5200]">This project is {project.status.toLowerCase()}, so its tasks can no longer change.</p>
      )}

      <div className="overflow-x-auto rounded-panel border border-line bg-surface px-6 py-5">
        <LifecycleStrip status={task.status} />
      </div>

      <div className="mt-2 grid gap-x-12 lg:grid-cols-[1.7fr_1fr]">
        <div className="divide-y divide-line">
          <Section title="Description">
            {task.description ? <p className="max-w-prose whitespace-pre-wrap text-sm text-ink-soft">{task.description}</p> : <p className="text-sm text-ink-faint">No description.</p>}
          </Section>

          <Section title="Depends on">
            <TaskDependencies task={task} canEdit={permissions.canManageTasks && !!projectActive} />
          </Section>

          <div className="py-5">
            <Tabs
              items={[{ id: 'discussion', label: 'Discussion' }, { id: 'files', label: 'Files' }, { id: 'history', label: 'History' }]}
              active={tab}
              onChange={setTab}
            />
            {tab === 'discussion' && <TaskDiscussion taskId={task.id} canComment={!!project?.myRole} />}
            {tab === 'files' && <TaskFiles taskId={task.id} canUpload={canUpload && !!projectActive} canDeleteAny={permissions.canManageTasks} currentUserId={user.id} />}
            {tab === 'history' && <TaskHistoryPanel taskId={task.id} />}
          </div>
        </div>

        <aside className="divide-y divide-line">
          <Section title="Details">
            <dl className="grid grid-cols-[6.5rem_1fr] gap-y-3 text-sm">
              <dt className="text-ink-soft">Assigned to</dt>
              <dd className="flex flex-wrap items-center gap-2">
                <AssigneeStack assignees={task.assignees} max={5} />
                {task.assignees.length > 0 && <span className="text-ink-soft">{task.assignees.map((a) => a.fullName).join(', ')}</span>}
              </dd>
              <dt className="text-ink-soft">Due</dt><dd>{task.dueDate ? formatDateTime(task.dueDate) : '—'}</dd>
              <dt className="text-ink-soft">Created by</dt><dd>{task.createdByName}</dd>
              <dt className="text-ink-soft">Created</dt><dd>{formatDate(task.createdAt)}</dd>
              {task.completedAt && (<><dt className="text-ink-soft">Completed</dt><dd>{formatDateTime(task.completedAt)}</dd></>)}
            </dl>
          </Section>

          {projectActive && (canManage || permissions.canManageTasks) && (
            <Section title="Manage">
              <div className="flex flex-wrap gap-2">
                {canManage && <Button variant="secondary" size="sm" onClick={() => setDialog('cancel')}>Cancel task</Button>}
                {permissions.canManageTasks && task.status !== 'Completed' && <Button variant="secondary" size="sm" onClick={() => setDialog('delete')}>Delete task</Button>}
              </div>
              <p className="mt-2 text-[13px] text-ink-faint">Cancelling or deleting needs a reason. Completed tasks can never be changed, reopened or deleted.</p>
            </Section>
          )}
        </aside>
      </div>

      <ConfirmDialog open={dialog === 'reject'} title="Reject this task" message="The task goes back to “In progress” and the assignees see your reason." reasonLabel="What needs to change?" confirmLabel="Reject task" loading={reject.isPending} onConfirm={(r) => reject.mutate(r)} onClose={close} />
      <ConfirmDialog open={dialog === 'rejectAssignment'} title="Reject your assignment" message="Tell the Team Leader why you cannot take this task. They decide what happens next." reasonLabel="Reason" confirmLabel="Send rejection" loading={rejectAssignment.isPending} onConfirm={(r) => rejectAssignment.mutate(r)} onClose={close} />
      <ConfirmDialog open={dialog === 'cancel'} title="Cancel this task" message="A cancelled task is closed and can no longer be edited." reasonLabel="Why is it cancelled?" confirmLabel="Cancel task" danger loading={cancel.isPending} onConfirm={(r) => cancel.mutate(r)} onClose={close} />
      <ConfirmDialog open={dialog === 'delete'} title="Delete this task" message="The task disappears from lists. Who deleted it and why stays in the activity log." reasonLabel="Why is it deleted?" confirmLabel="Delete task" danger loading={remove.isPending} onConfirm={(r) => remove.mutate(r)} onClose={close} />

      {editing && <EditTaskModal task={task} open onClose={() => setEditing(false)} />}
      {assigning && <AssignTaskModal task={task} open onClose={() => setAssigning(false)} />}
    </>
  )
}
