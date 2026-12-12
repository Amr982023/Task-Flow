import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { tasksApi } from '@/api/tasks'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Field, TextArea, TextInput } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { useAction } from '@/hooks/useAction'
import { useIdempotencyKey } from '@/hooks/useIdempotencyKey'
import { formatDate, formatRelative } from '@/lib/format'
import { extensionStatusLabel } from '@/lib/labels'
import type { ProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'
import type { Project } from '@/types/projects/Project'

export function ProjectRequestsTab({ project, permissions, isAdmin }: { project: Project; permissions: ProjectPermissions; isAdmin: boolean }) {
  const rejections = useQuery({ queryKey: qk.projectRejections(project.id), queryFn: () => tasksApi.rejections(project.id) })
  const extensions = useQuery({ queryKey: qk.projectExtensions(project.id), queryFn: () => projectsApi.extensions(project.id) })
  const [requesting, setRequesting] = useState(false)

  const handle = useAction((v: { id: number; unassign: boolean }) => tasksApi.handleRejection(v.id, { unassignEmployee: v.unassign }), {
    success: 'Rejection handled.',
    invalidate: [qk.projectRejections(project.id) as never, ['task']],
  })

  const canHandle = permissions.canReview || isAdmin
  const hasPending = extensions.data?.some((e) => e.status === 'Pending')

  return (
    <div className="divide-y divide-line">
      <Section title="Employee rejections" description="Employees can reject a task assigned to them, with a reason. A Team Leader decides what happens next.">
        {rejections.isLoading && <Spinner />}
        {rejections.isError && <ErrorNotice error={rejections.error} onRetry={() => rejections.refetch()} />}
        {rejections.data && (rejections.data.items.length === 0 ? (
          <p className="text-sm text-ink-faint">No pending rejections.</p>
        ) : (
          <ul className="divide-y divide-line-soft">
            {rejections.data.items.map((r) => (
              <li key={r.id} className="py-3">
                <p className="text-sm"><span className="font-medium">{r.userName}</span> rejected <Link to={`/tasks/${r.taskId}`} className="font-medium text-brand hover:underline">{r.taskTitle}</Link> <span className="text-ink-faint">{formatRelative(r.createdAt)}</span></p>
                <p className="mt-1 text-sm text-ink-soft">“{r.reason}”</p>
                {canHandle && (
                  <div className="mt-2 flex gap-2">
                    <Button size="sm" variant="secondary" loading={handle.isPending} onClick={() => handle.mutate({ id: r.id, unassign: false })}>Keep assigned, mark handled</Button>
                    <Button size="sm" variant="secondary" loading={handle.isPending} onClick={() => handle.mutate({ id: r.id, unassign: true })}>Unassign and mark handled</Button>
                  </div>
                )}
              </li>
            ))}
          </ul>
        ))}
      </Section>

      <Section
        title="End-date extensions"
        description="The Project Manager requests more time; the Admin approves or rejects."
        actions={permissions.canManageMembers && !isAdmin && project.status === 'Active' && !hasPending && (
          <Button variant="secondary" onClick={() => setRequesting(true)}>Request extension</Button>
        )}
      >
        {extensions.isLoading && <Spinner />}
        {extensions.data && (extensions.data.length === 0 ? (
          <EmptyState title="No extension requests" description="If the project needs more time, the Project Manager can ask for a new end date here." />
        ) : (
          <ul className="divide-y divide-line-soft">
            {extensions.data.map((e) => (
              <li key={e.id} className="py-3 text-sm">
                <p><span className="font-medium">{e.requestedByName}</span> asked for {formatDate(e.proposedEndDate)} <span className="text-ink-faint">· {extensionStatusLabel[e.status]}</span></p>
                <p className="text-ink-soft">{e.reason}</p>
                {e.decisionReason && <p className="text-[13px] text-ink-faint">Decision: {e.decisionReason}</p>}
              </li>
            ))}
          </ul>
        ))}
      </Section>

      <RequestExtensionModal projectId={project.id} open={requesting} onClose={() => setRequesting(false)} />
    </div>
  )
}

function RequestExtensionModal({ projectId, open, onClose }: { projectId: number; open: boolean; onClose: () => void }) {
  const [key, renewKey] = useIdempotencyKey()
  const { register, handleSubmit, reset, formState } = useForm<{ proposedEndDate: string; reason: string }>()

  const request = useAction((v: { proposedEndDate: string; reason: string }) => projectsApi.requestExtension(projectId, v, key), {
    success: 'Extension requested. An administrator will review it.',
    invalidate: [qk.projectExtensions(projectId) as never, ['extensions']],
    onSuccess: () => { renewKey(); reset(); onClose() },
  })

  return (
    <Modal
      open={open}
      title="Request an extension"
      onClose={onClose}
      size="sm"
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button loading={request.isPending} onClick={handleSubmit((v) => request.mutate(v))}>Send request</Button></>}
    >
      <form className="flex flex-col gap-4" onSubmit={handleSubmit((v) => request.mutate(v))} noValidate>
        <Field label="Proposed end date" htmlFor="x-date" error={formState.errors.proposedEndDate?.message}>
          <TextInput id="x-date" type="date" invalid={!!formState.errors.proposedEndDate} {...register('proposedEndDate', { required: 'Pick the new end date.' })} />
        </Field>
        <Field label="Why is more time needed?" htmlFor="x-reason" error={formState.errors.reason?.message}>
          <TextArea id="x-reason" rows={4} invalid={!!formState.errors.reason} {...register('reason', { required: 'Explain the reason.' })} />
        </Field>
      </form>
    </Modal>
  )
}
