import clsx from 'clsx'
import { projectStatusLabel } from '@/lib/labels'
import type { ProjectStatus } from '@/types/enums/ProjectStatus'

const tones: Record<ProjectStatus, string> = {
  Active: 'bg-ok-soft text-[#1d5c39]',
  Archived: 'bg-line-soft text-ink-soft',
  Completed: 'bg-info-soft text-[#1f3fa8]',
}

export function ProjectStatusBadge({ status }: { status: ProjectStatus }) {
  return <span className={clsx('inline-block rounded-[4px] px-2 py-0.5 text-[12px] font-medium', tones[status])}>{projectStatusLabel[status]}</span>
}
