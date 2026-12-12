import { Avatar } from '@/components/ui/Avatar'
import type { Assignee } from '@/types/tasks/Assignee'

export function AssigneeStack({ assignees, max = 3 }: { assignees: Assignee[]; max?: number }) {
  if (assignees.length === 0) return <span className="text-[13px] text-ink-faint">Unassigned</span>

  const shown = assignees.slice(0, max)
  const extra = assignees.length - shown.length

  return (
    <span className="flex items-center">
      <span className="flex -space-x-1">
        {shown.map((a) => (
          <Avatar key={a.id} name={a.fullName} size={24} className="ring-2 ring-surface" />
        ))}
      </span>
      {extra > 0 && <span className="ml-1.5 text-[13px] text-ink-soft">+{extra}</span>}
    </span>
  )
}
