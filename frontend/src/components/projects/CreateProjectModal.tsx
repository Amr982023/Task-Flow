import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { Button } from '@/components/ui/Button'
import { Field, TextArea, TextInput } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { UserPicker } from '@/components/ui/UserPicker'
import { useAction } from '@/hooks/useAction'
import { useIdempotencyKey } from '@/hooks/useIdempotencyKey'
import type { UserSummary } from '@/types/users/UserSummary'

interface FormValues {
  name: string
  description: string
  startDate: string
  endDate: string
}

export function CreateProjectModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const navigate = useNavigate()
  const [manager, setManager] = useState<UserSummary | null>(null)
  const [key, renewKey] = useIdempotencyKey()
  const { register, handleSubmit, reset, formState } = useForm<FormValues>()

  const create = useAction(
    (v: FormValues) =>
      projectsApi.create(
        { name: v.name, description: v.description || null, startDate: v.startDate, endDate: v.endDate || null, projectManagerId: manager?.id ?? null },
        key,
      ),
    {
      success: 'Project created.',
      invalidate: [['projects']],
      onSuccess: (project) => {
        renewKey()
        reset()
        setManager(null)
        onClose()
        navigate(`/projects/${project.id}`)
      },
    },
  )

  return (
    <Modal
      open={open}
      title="New project"
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>Cancel</Button>
          <Button loading={create.isPending} onClick={handleSubmit((v) => create.mutate(v))}>Create project</Button>
        </>
      }
    >
      <form className="flex flex-col gap-4" onSubmit={handleSubmit((v) => create.mutate(v))} noValidate>
        <Field label="Name" htmlFor="p-name" error={formState.errors.name?.message}>
          <TextInput id="p-name" invalid={!!formState.errors.name} {...register('name', { required: 'Give the project a name.', maxLength: { value: 150, message: 'Keep it under 150 characters.' } })} />
        </Field>
        <Field label="Description" htmlFor="p-desc">
          <TextArea id="p-desc" rows={3} {...register('description')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Start date" htmlFor="p-start" error={formState.errors.startDate?.message}>
            <TextInput id="p-start" type="date" invalid={!!formState.errors.startDate} {...register('startDate', { required: 'Pick a start date.' })} />
          </Field>
          <Field label="End date" htmlFor="p-end" hint="Optional.">
            <TextInput id="p-end" type="date" {...register('endDate')} />
          </Field>
        </div>
        <Field label="Project Manager" hint="Tasks cannot be created until a Project Manager is assigned. You can set it later.">
          <UserPicker value={manager} onChange={setManager} />
        </Field>
      </form>
    </Modal>
  )
}
