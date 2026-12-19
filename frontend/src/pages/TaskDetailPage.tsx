import { useQuery } from '@tanstack/react-query'
import { Check, Lock, Pencil, Play, Send, Trash2, UserPlus, X } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { tasksApi } from '@/api/tasks'
import { TaskBoard } from '@/components/board/TaskBoard'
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
import { Spinner } from '@/components/ui/Spinner'
import { Tabs } from '@/components/ui/Tabs'
import { useAction } from '@/hooks/useAction'
import { useCurrentUser, useIsAdmin } from '@/hooks/useAuth'
import { formatDate, formatDateTime } from '@/lib/format'
import { getProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'

type Dialog = 'reject' | 'rejectAssignment' | 'cancel' | 'delete' | null

/**
 * A task opens as a panel beside the board it came from: the lifecycle stays visible on the left,
 * the review decision sits at the top of the panel, and closing it puts you back on the board.
 */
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
  const board = useQuery({
    queryKey: qk.projectTasks(task?.projectId ?? 0, { pageSize: 200 }),
    queryFn: () => tasksApi.listByProject(task!.projectId, { pageSize: 200 }),
    enabled: !!task,
  })

  const refresh = [['task', id], ['project', task?.projectId ?? 0], ['tasks'], ['dashboard'], ['notifications']]
  const close = () => setDialog(null)

  const start = useAction(() => tasksApi.start(id, task!.rowVersion), { success: 'Task started.', invalidate: refresh })
  const submit = useAction(() => tasksApi.submit(id, task!.rowVersion), { success: 'Submitted for review.', invalidate: refresh })
  const approve = useAction(() => tasksApi.approve(id, task!.rowVersion), { success: 'Task approved and completed.', invalidate: refresh })
  const reject = useAction((reason: string) => tasksApi.reject(id, { reason, rowVersion: task!.rowVersion }), { success: 'Task sent back to the team.', invalidate: refresh, onSuccess: close })
  const rejectAssignment = useAction((reason: string) => tasksApi.rejectAssignment(id, { reason }), { success: 'Your rejection was sent to the Team Leader.', invalidate: [['project', task?.projectId ?? 0]], onSuccess: close })
  const cancel = useAction((reason: string) => tasksApi.cancel(id, { reason, rowVersion: task!.rowVersion }), { success: 'Task cancelled.', invalidate: refresh, onSuccess: close })
  const remove = useAction((reason: string) => tasksApi.remove(id, { reason, rowVersion: task!.rowVersion }), {
    success: 'Task deleted.', invalidate: refresh, onSuccess: () => navigate(`/projects/${task!.projectId}?tab=board`, { replace: true }),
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
    <div className="flex h-full min-h-0">
      <section className="hidden min-w-0 flex-1 flex-col overflow-hidden xl:flex">
        <div className="flex items-center justify-between gap-3 border-b border-line bg-surface px-4 py-2.5">
          <div className="flex min-w-0 items-center gap-2 text-[12px]">
            <Link to={`/projects/${task.projectId}?tab=board`} className="truncate text-ink-faint hover:text-brand">{task.projectName}</Link>
            <span className="text-ink-faint">/</span>
            <span className="font-medium text-ink">Board</span>
          </div>
          <span className="shrink-0 text-[11px] text-ink-faint">Open another task to swap the panel</span>
        </div>
        <div className="flex-1 overflow-y-auto px-4 py-3">
          {board.isLoading ? (
            <Spinner />
          ) : (
            <TaskBoard
              tasks={board.data?.items ?? []}
              highlightId={task.id}
              gate={permissions.canReview}
              maxColumnHeight="calc(100vh - 190px)"
              minColumn={168}
              initialVisible={6}
            />
          )}
        </div>
      </section>

      <aside className="anim-panel flex h-full w-full min-w-0 flex-col border-line bg-surface xl:w-[690px] xl:shrink-0 xl:border-l xl:shadow-[-28px_0_36px_-28px_rgba(16,24,40,0.22)]">
        <div className="border-b border-line-soft px-5 py-3">
          <div className="flex items-center gap-2">
            <span className="font-display text-[11px] text-ink-faint">TF-{task.id}</span>
            <StatusBadge status={task.status} />
            {task.isOverdue && (
              <span className="pill bg-danger-soft text-danger"><i aria-hidden style={{ background: 'var(--color-danger)' }} />Overdue</span>
            )}
            <Link
              to={`/projects/${task.projectId}?tab=board`}
              aria-label="Close the task panel"
              className="ml-auto rounded-[7px] p-1.5 text-ink-faint hover:bg-shell hover:text-ink"
            >
              <X className="h-4 w-4" />
            </Link>
          </div>

          <h1 className="mt-1.5 text-[19px] leading-[1.3]">{task.title}</h1>

          <div className="mt-2 flex flex-wrap items-center gap-x-3 gap-y-1.5 text-[11.5px] text-ink-faint">
            <PriorityBadge priority={task.priority} />
            <span className="flex items-center gap-1.5">
              <span aria-hidden className="h-[2px] w-[2px] rounded-full bg-[#d0d5dd]" />
              Due {task.dueDate ? formatDateTime(task.dueDate) : 'not set'}
            </span>
            <span className="flex items-center gap-1.5">
              <span aria-hidden className="h-[2px] w-[2px] rounded-full bg-[#d0d5dd]" />
              {task.assignees.length} {task.assignees.length === 1 ? 'assignee' : 'assignees'}
            </span>
            <AssigneeStack assignees={task.assignees} max={5} />
          </div>
        </div>

        {task.status === 'UnderReview' && (
          <div className="border-b border-[#f7dfb5] bg-warn-soft px-5 py-3">
            <div className="flex items-start gap-2">
              <Lock className="mt-0.5 h-3.5 w-3.5 shrink-0 text-warn-ink" aria-hidden />
              <div className="min-w-0">
                <p className="text-[12px] font-semibold text-warn-ink">Waiting for a Team Leader</p>
                <p className="mt-0.5 text-[11.5px] leading-snug text-[#93370d]">
                  Submitted for review. Only a Team Leader can approve, and approving completes the task in the same step.
                  Rejecting sends it back to In progress with your reason.
                </p>
              </div>
            </div>
            {canReview && projectActive ? (
              <div className="mt-2.5 flex flex-wrap gap-2">
                <Button size="sm" variant="secondary" className="border-[#f7dfb5] text-warn-ink hover:bg-[#fde8c7]" onClick={() => setDialog('reject')}>
                  <X className="h-3.5 w-3.5" aria-hidden /> Reject with a reason
                </Button>
                <Button size="sm" loading={approve.isPending} onClick={() => approve.mutate()}>
                  <Check className="h-3.5 w-3.5" aria-hidden /> Approve and complete
                </Button>
              </div>
            ) : (
              <p className="mt-2 text-[11px] text-[#b54708]">
                {permissions.canManageTasks && !canReview
                  ? 'Only a Team Leader can decide on this review, not even an administrator.'
                  : projectActive
                    ? 'A Team Leader will pick this up.'
                    : 'This project is closed, so the review cannot be decided.'}
              </p>
            )}
          </div>
        )}

        <div className="min-h-0 flex-1 overflow-y-auto px-5 py-4">
          <div className="mb-3.5">
            <LifecycleStrip status={task.status} />
          </div>

          <h2 className="mb-1 text-[12px] font-semibold uppercase tracking-[0.05em] text-ink-faint">Description</h2>
          {task.description ? (
            <p className="whitespace-pre-wrap text-[12.5px] leading-relaxed text-ink-soft">{task.description}</p>
          ) : (
            <p className="text-[12.5px] text-ink-faint">No description.</p>
          )}

          <div className="mt-4 rounded-[11px] border border-line px-3.5 py-3">
            <h2 className="mb-1.5 text-[12px] font-semibold uppercase tracking-[0.05em] text-ink-faint">Depends on</h2>
            <TaskDependencies task={task} canEdit={permissions.canManageTasks && !!projectActive} />
          </div>

          <dl className="mt-4 grid grid-cols-2 gap-x-4 gap-y-2 rounded-[11px] border border-line px-3.5 py-3 text-[12px]">
            <div>
              <dt className="text-[11px] text-ink-faint">Assigned to</dt>
              <dd className="mt-0.5 text-ink">{task.assignees.length ? task.assignees.map((a) => a.fullName).join(', ') : 'Unassigned'}</dd>
            </div>
            <div>
              <dt className="text-[11px] text-ink-faint">Due</dt>
              <dd className="mt-0.5 text-ink">{task.dueDate ? formatDateTime(task.dueDate) : 'Not set'}</dd>
            </div>
            <div>
              <dt className="text-[11px] text-ink-faint">Created by</dt>
              <dd className="mt-0.5 text-ink">{task.createdByName}</dd>
            </div>
            <div>
              <dt className="text-[11px] text-ink-faint">Created</dt>
              <dd className="mt-0.5 text-ink">{formatDate(task.createdAt)}</dd>
            </div>
            {task.completedAt && (
              <div>
                <dt className="text-[11px] text-ink-faint">Completed</dt>
                <dd className="mt-0.5 text-ink">{formatDateTime(task.completedAt)}</dd>
              </div>
            )}
          </dl>

          <div className="mt-4">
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

        <div className="mt-auto flex flex-wrap items-center gap-2 border-t border-line-soft px-5 py-2.5">
          {projectActive && canStart && (
            <Button size="sm" loading={start.isPending} onClick={() => start.mutate()}><Play className="h-3.5 w-3.5" aria-hidden /> Start work</Button>
          )}
          {projectActive && canSubmit && (
            <Button size="sm" loading={submit.isPending} onClick={() => submit.mutate()}><Send className="h-3.5 w-3.5" aria-hidden /> Submit for review</Button>
          )}
          {projectActive && canRejectAssignment && (
            <Button size="sm" variant="secondary" onClick={() => setDialog('rejectAssignment')}>Reject my assignment</Button>
          )}
          {finished && <p className="text-[12px] text-ink-faint">This task is {task.status.toLowerCase()} and can no longer change.</p>}
          {!projectActive && !finished && <p className="text-[12px] text-ink-faint">The project is closed, so this task cannot change.</p>}

          <div className="ml-auto flex items-center gap-1.5">
            {projectActive && canManage && (
              <Button size="sm" variant="ghost" onClick={() => setAssigning(true)}><UserPlus className="h-3.5 w-3.5" aria-hidden /> {task.assignees.length ? 'Reassign' : 'Assign'}</Button>
            )}
            {projectActive && canManage && (
              <Button size="sm" variant="ghost" onClick={() => setEditing(true)}><Pencil className="h-3.5 w-3.5" aria-hidden /> Edit</Button>
            )}
            {projectActive && canManage && (
              <Button size="sm" variant="ghost" onClick={() => setDialog('cancel')}>Cancel task</Button>
            )}
            {projectActive && permissions.canManageTasks && task.status !== 'Completed' && (
              <Button size="sm" variant="ghost" className="text-danger hover:bg-danger-soft" onClick={() => setDialog('delete')}>
                <Trash2 className="h-3.5 w-3.5" aria-hidden /> Delete
              </Button>
            )}
          </div>
        </div>
      </aside>

      <ConfirmDialog open={dialog === 'reject'} title="Reject this task" message="The task goes back to “In progress” and the assignees see your reason." reasonLabel="What needs to change?" confirmLabel="Reject task" loading={reject.isPending} onConfirm={(r) => reject.mutate(r)} onClose={close} />
      <ConfirmDialog open={dialog === 'rejectAssignment'} title="Reject your assignment" message="Tell the Team Leader why you cannot take this task. They decide what happens next." reasonLabel="Reason" confirmLabel="Send rejection" loading={rejectAssignment.isPending} onConfirm={(r) => rejectAssignment.mutate(r)} onClose={close} />
      <ConfirmDialog open={dialog === 'cancel'} title="Cancel this task" message="A cancelled task is closed and can no longer be edited. The reason is kept in the history." reasonLabel="Why is it cancelled?" confirmLabel="Cancel task" danger loading={cancel.isPending} onConfirm={(r) => cancel.mutate(r)} onClose={close} />
      <ConfirmDialog open={dialog === 'delete'} title="Delete this task" message="The task disappears from lists. Who deleted it and why stays in the activity log." reasonLabel="Why is it deleted?" confirmLabel="Delete task" danger loading={remove.isPending} onConfirm={(r) => remove.mutate(r)} onClose={close} />

      {editing && <EditTaskModal task={task} open onClose={() => setEditing(false)} />}
      {assigning && <AssignTaskModal task={task} open onClose={() => setAssigning(false)} />}
    </div>
  )
}
