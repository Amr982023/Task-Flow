import { useForm } from 'react-hook-form'
import { tasksApi } from '@/api/tasks'
import { Button } from '@/components/ui/Button'
import { Field, Select, TextArea, TextInput } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { useAction } from '@/hooks/useAction'
import { isoToLocalInput, localInputToIso } from '@/lib/format'
import { allPriorities, priorityLabel } from '@/lib/labels'
import type { TaskPriority } from '@/types/enums/TaskPriority'
import type { TaskDetails } from '@/types/tasks/TaskDetails'

interface FormValues {
  title: string
  description: string
  priority: TaskPriority
  dueDate: string
}

export function EditTaskModal({ task, open, onClose }: { task: TaskDetails; open: boolean; onClose: () => void }) {
  const { register, handleSubmit, formState } = useForm<FormValues>({
    defaultValues: { title: task.title, description: task.description ?? '', priority: task.priority, dueDate: isoToLocalInput(task.dueDate) },
  })

  const save = useAction(
    (v: FormValues) =>
      // rowVersion = the version this screen loaded: if someone saved in the meantime the API answers 409.
      tasksApi.update(task.id, { title: v.title, description: v.description || null, priority: v.priority, dueDate: localInputToIso(v.dueDate), rowVersion: task.rowVersion }),
    { success: 'Task updated.', invalidate: [['task', task.id], ['project', task.projectId], ['tasks']], onSuccess: onClose },
  )

  return (
    <Modal
      open={open}
      title="Edit task"
      onClose={onClose}
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button loading={save.isPending} onClick={handleSubmit((v) => save.mutate(v))}>Save changes</Button></>}
    >
      <form className="flex flex-col gap-4" onSubmit={handleSubmit((v) => save.mutate(v))} noValidate>
        <Field label="Title" htmlFor="e-title" error={formState.errors.title?.message}>
          <TextInput id="e-title" invalid={!!formState.errors.title} {...register('title', { required: 'The task needs a title.' })} />
        </Field>
        <Field label="Description" htmlFor="e-desc"><TextArea id="e-desc" rows={4} {...register('description')} /></Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Priority" htmlFor="e-prio">
            <Select id="e-prio" {...register('priority')}>{allPriorities.map((p) => <option key={p} value={p}>{priorityLabel[p]}</option>)}</Select>
          </Field>
          <Field label="Due date" htmlFor="e-due"><TextInput id="e-due" type="datetime-local" {...register('dueDate')} /></Field>
        </div>
      </form>
    </Modal>
  )
}
