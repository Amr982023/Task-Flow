import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { projectsApi } from '@/api/projects'
import { tasksApi } from '@/api/tasks'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { Field, TextArea } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { useAction } from '@/hooks/useAction'
import { qk } from '@/lib/queryKeys'
import type { TaskDetails } from '@/types/tasks/TaskDetails'

export function AssignTaskModal({ task, open, onClose }: { task: TaskDetails; open: boolean; onClose: () => void }) {
  const [selected, setSelected] = useState<number[]>(task.assignees.map((a) => a.id))
  const [reason, setReason] = useState('')
  const hadAssignees = task.assignees.length > 0

  const members = useQuery({ queryKey: qk.members(task.projectId), queryFn: () => projectsApi.members(task.projectId), enabled: open })
  const employees = (members.data ?? []).filter((m) => m.role === 'Employee' && m.isActive)

  const save = useAction(
    () => tasksApi.changeAssignees(task.id, { userIds: selected, reason: reason.trim() || null, rowVersion: task.rowVersion }),
    { success: 'Assignees updated.', invalidate: [['task', task.id], ['project', task.projectId], ['tasks']], onSuccess: () => { setReason(''); onClose() } },
  )

  const toggle = (id: number) => setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]))
  const reasonMissing = hadAssignees && reason.trim() === ''

  return (
    <Modal
      open={open}
      title={hadAssignees ? 'Change assignees' : 'Assign task'}
      onClose={onClose}
      size="sm"
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button disabled={selected.length === 0 || reasonMissing} loading={save.isPending} onClick={() => save.mutate()}>Save</Button></>}
    >
      <div className="flex flex-col gap-4">
        <ul className="max-h-56 divide-y divide-line-soft overflow-y-auto rounded-control border border-line">
          {employees.map((m) => (
            <li key={m.userId}>
              <label className="flex cursor-pointer items-center gap-3 px-3 py-2 text-sm hover:bg-canvas">
                <input type="checkbox" className="h-4 w-4 accent-[var(--color-brand)]" checked={selected.includes(m.userId)} onChange={() => toggle(m.userId)} />
                <Avatar name={m.fullName} size={24} />{m.fullName}
              </label>
            </li>
          ))}
          {!members.isLoading && employees.length === 0 && <li className="px-3 py-3 text-[13px] text-ink-faint">This project has no employees to assign.</li>}
        </ul>
        {hadAssignees && (
          <Field label="Reason for the change" hint="Required. It is recorded with the previous and new assignees.">
            <TextArea rows={3} value={reason} onChange={(e) => setReason(e.target.value)} />
          </Field>
        )}
        <p className="text-[13px] text-ink-faint">All assignees share one task status. Changing assignees does not change the status.</p>
      </div>
    </Modal>
  )
}
