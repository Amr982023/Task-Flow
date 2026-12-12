import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { projectsApi } from '@/api/projects'
import { tasksApi } from '@/api/tasks'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { Field, Select, TextArea, TextInput } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { useAction } from '@/hooks/useAction'
import { useIdempotencyKey } from '@/hooks/useIdempotencyKey'
import { localInputToIso } from '@/lib/format'
import { allPriorities, priorityLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { TaskPriority } from '@/types/enums/TaskPriority'

interface FormValues {
  title: string
  description: string
  priority: TaskPriority
  dueDate: string
}

interface CreateTaskModalProps {
  projectId: number
  open: boolean
  onClose: () => void
}

export function CreateTaskModal({ projectId, open, onClose }: CreateTaskModalProps) {
  const [assigneeIds, setAssigneeIds] = useState<number[]>([])
  const [key, renewKey] = useIdempotencyKey()
  const { register, handleSubmit, reset, formState } = useForm<FormValues>({ defaultValues: { priority: 'Medium' } })

  const members = useQuery({ queryKey: qk.members(projectId), queryFn: () => projectsApi.members(projectId), enabled: open })
  const employees = (members.data ?? []).filter((m) => m.role === 'Employee' && m.isActive)

  const create = useAction(
    (v: FormValues) =>
      tasksApi.create(
        projectId,
        { title: v.title, description: v.description || null, priority: v.priority, dueDate: localInputToIso(v.dueDate), assigneeIds },
        key,
      ),
    {
      success: 'Task created.',
      invalidate: [['project', projectId], ['dashboard'], ['tasks']],
      onSuccess: () => {
        renewKey()
        reset({ priority: 'Medium' })
        setAssigneeIds([])
        onClose()
      },
    },
  )

  const toggle = (id: number) => setAssigneeIds((ids) => (ids.includes(id) ? ids.filter((x) => x !== id) : [...ids, id]))

  return (
    <Modal
      open={open}
      title="New task"
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>Cancel</Button>
          <Button loading={create.isPending} onClick={handleSubmit((v) => create.mutate(v))}>Create task</Button>
        </>
      }
    >
      <form className="flex flex-col gap-4" onSubmit={handleSubmit((v) => create.mutate(v))} noValidate>
        <Field label="Title" htmlFor="t-title" error={formState.errors.title?.message}>
          <TextInput id="t-title" invalid={!!formState.errors.title} {...register('title', { required: 'Give the task a title.', maxLength: { value: 200, message: 'Keep it under 200 characters.' } })} />
        </Field>
        <Field label="Description" htmlFor="t-desc">
          <TextArea id="t-desc" rows={3} {...register('description')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Priority" htmlFor="t-priority">
            <Select id="t-priority" {...register('priority')}>
              {allPriorities.map((p) => <option key={p} value={p}>{priorityLabel[p]}</option>)}
            </Select>
          </Field>
          <Field label="Due date" htmlFor="t-due" hint="Optional.">
            <TextInput id="t-due" type="datetime-local" {...register('dueDate')} />
          </Field>
        </div>

        <fieldset>
          <legend className="mb-1.5 text-[13px] font-medium">Assign to</legend>
          {members.isLoading && <p className="text-[13px] text-ink-faint">Loading the team…</p>}
          {!members.isLoading && employees.length === 0 && (
            <p className="text-[13px] text-ink-faint">This project has no employees yet. You can create the task now and assign it later.</p>
          )}
          <ul className="max-h-44 divide-y divide-line-soft overflow-y-auto rounded-control border border-line">
            {employees.map((m) => (
              <li key={m.userId}>
                <label className="flex cursor-pointer items-center gap-3 px-3 py-2 text-sm hover:bg-canvas">
                  <input type="checkbox" checked={assigneeIds.includes(m.userId)} onChange={() => toggle(m.userId)} className="h-4 w-4 accent-[var(--color-brand)]" />
                  <Avatar name={m.fullName} size={24} />
                  {m.fullName}
                </label>
              </li>
            ))}
          </ul>
        </fieldset>
      </form>
    </Modal>
  )
}
