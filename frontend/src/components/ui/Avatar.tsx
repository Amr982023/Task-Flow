import clsx from 'clsx'
import { initials } from '@/lib/format'

/** A stable colour per person: the same name always gets the same circle. */
const palette = ['#6b5bd2', '#e26d5c', '#2f9e8f', '#c98a2e', '#7a8ba6', '#8e5bb5', '#3f7cc4']

function toneFor(name: string): string {
  let hash = 0
  for (let i = 0; i < name.length; i += 1) hash = (hash * 31 + name.charCodeAt(i)) % 997
  return palette[hash % palette.length]
}

export function Avatar({ name, size = 26, className }: { name: string; size?: number; className?: string }) {
  return (
    <span
      title={name}
      aria-label={name}
      style={{ width: size, height: size, fontSize: Math.max(9, size * 0.38), background: toneFor(name) }}
      className={clsx('inline-flex shrink-0 items-center justify-center rounded-full font-semibold text-white', className)}
    >
      {initials(name)}
    </span>
  )
}
