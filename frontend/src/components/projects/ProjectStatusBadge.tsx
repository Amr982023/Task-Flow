import clsx from 'clsx'
import { projectStatusLabel } from '@/lib/labels'
import type { ProjectStatus } from '@/types/enums/ProjectStatus'

const tones: Record<ProjectStatus, string> = {
  Active: 'bg-ok-soft text-ok-ink',
  Archived: 'bg-shell text-ink-faint',
  Completed: 'bg-info-soft text-info-ink',
}

export function ProjectStatusBadge({ status }: { status: ProjectStatus }) {
  return <span className={clsx('inline-flex h-[22px] items-center rounded-[6px] px-2 text-[11.5px] font-medium', tones[status])}>{projectStatusLabel[status]}</span>
}
