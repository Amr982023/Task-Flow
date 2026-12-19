import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { Checkbox, Field, TextArea, TextInput } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { Section } from '@/components/ui/Section'
import { useAction } from '@/hooks/useAction'
import type { ProjectPermissions } from '@/lib/permissions'
import type { Project } from '@/types/projects/Project'

interface FormValues {
  name: string
  description: string
  startDate: string
  endDate: string
}

export function ProjectSettingsTab({ project, permissions, isAdmin }: { project: Project; permissions: ProjectPermissions; isAdmin: boolean }) {
  const navigate = useNavigate()
  const [confirm, setConfirm] = useState<'archive' | 'reactivate' | 'delete' | null>(null)
  const [completing, setCompleting] = useState(false)
  const [cancelOpen, setCancelOpen] = useState(false)
  const refresh = [['project', project.id], ['projects'], ['dashboard']]

  const { register, handleSubmit, formState } = useForm<FormValues>({
    defaultValues: {
      name: project.name,
      description: project.description ?? '',
      startDate: project.startDate,
      endDate: project.endDate ?? '',
    },
  })

  const save = useAction(
    (v: FormValues) =>
      projectsApi.update(project.id, { name: v.name, description: v.description || null, startDate: v.startDate, endDate: v.endDate || null, rowVersion: project.rowVersion }),
    { success: 'Project saved.', invalidate: refresh },
  )
  const archive = useAction(() => projectsApi.archive(project.id, project.rowVersion), { success: 'Project archived.', invalidate: refresh, onSuccess: () => setConfirm(null) })
  const reactivate = useAction(() => projectsApi.reactivate(project.id, project.rowVersion), { success: 'Project reactivated.', invalidate: refresh, onSuccess: () => setConfirm(null) })
  const complete = useAction(() => projectsApi.complete(project.id, { cancelOpenTasks: cancelOpen, rowVersion: project.rowVersion }), {
    success: 'Project completed.', invalidate: refresh, onSuccess: () => setCompleting(false),
  })
  const remove = useAction(() => projectsApi.remove(project.id), {
    success: 'Project deleted.', invalidate: [['projects']], onSuccess: () => navigate('/projects', { replace: true }),
  })

  return (
    <div className="flex flex-col gap-4">
      {isAdmin && (
        <Section title="Project details" description="Only an administrator can change the core information.">
          <form className="flex max-w-xl flex-col gap-4" onSubmit={handleSubmit((v) => save.mutate(v))} noValidate>
            <Field label="Name" htmlFor="s-name" error={formState.errors.name?.message}>
              <TextInput id="s-name" invalid={!!formState.errors.name} {...register('name', { required: 'The project needs a name.' })} />
            </Field>
            <Field label="Description" htmlFor="s-desc"><TextArea id="s-desc" rows={3} {...register('description')} /></Field>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Start date" htmlFor="s-start"><TextInput id="s-start" type="date" {...register('startDate', { required: true })} /></Field>
              <Field label="End date" htmlFor="s-end"><TextInput id="s-end" type="date" {...register('endDate')} /></Field>
            </div>
            <div><Button type="submit" loading={save.isPending} disabled={project.status === 'Archived'}>Save changes</Button></div>
          </form>
        </Section>
      )}

      <Section title="Project lifecycle" description="Completing is an explicit decision: finishing every task does not complete the project by itself.">
        <div className="flex flex-wrap gap-3">
          {permissions.canCompleteProject && project.status === 'Active' && <Button onClick={() => setCompleting(true)}>Complete project</Button>}
          {isAdmin && project.status !== 'Archived' && <Button variant="secondary" onClick={() => setConfirm('archive')}>Archive</Button>}
          {isAdmin && project.status === 'Archived' && <Button variant="secondary" onClick={() => setConfirm('reactivate')}>Reactivate</Button>}
          {isAdmin && <Button variant="secondary" className="text-danger hover:bg-danger-soft" onClick={() => setConfirm('delete')}>Delete project</Button>}
        </div>
        {!permissions.canCompleteProject && !isAdmin && <p className="text-sm text-ink-faint">Only the Project Manager or an administrator can change the project's lifecycle.</p>}
      </Section>

      <Modal
        open={completing}
        title="Complete project"
        onClose={() => setCompleting(false)}
        size="sm"
        footer={<><Button variant="secondary" onClick={() => setCompleting(false)}>Not yet</Button><Button loading={complete.isPending} onClick={() => complete.mutate()}>Complete project</Button></>}
      >
        <p className="mb-3 text-sm text-ink-soft">A completed project accepts no new tasks. If tasks are still unfinished you must choose what happens to them.</p>
        <Checkbox label="Cancel all unfinished tasks" checked={cancelOpen} onChange={(e) => setCancelOpen(e.target.checked)} />
      </Modal>

      <ConfirmDialog open={confirm === 'archive'} title="Archive project" message="No new tasks or members can be added while archived. All data is kept and you can reactivate it later." confirmLabel="Archive" loading={archive.isPending} onConfirm={() => archive.mutate()} onClose={() => setConfirm(null)} />
      <ConfirmDialog open={confirm === 'reactivate'} title="Reactivate project" confirmLabel="Reactivate" loading={reactivate.isPending} onConfirm={() => reactivate.mutate()} onClose={() => setConfirm(null)} />
      <ConfirmDialog open={confirm === 'delete'} title="Delete project permanently" message="This only works for a project that never had members or tasks. Otherwise archive it instead." confirmLabel="Delete" danger loading={remove.isPending} onConfirm={() => remove.mutate()} onClose={() => setConfirm(null)} />
    </div>
  )
}
