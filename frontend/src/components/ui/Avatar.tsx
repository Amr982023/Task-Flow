import clsx from 'clsx'
import { initials } from '@/lib/format'

export function Avatar({ name, size = 28, className }: { name: string; size?: number; className?: string }) {
  return (
    <span
      title={name}
      aria-label={name}
      style={{ width: size, height: size, fontSize: size * 0.4 }}
      className={clsx('inline-flex shrink-0 items-center justify-center rounded-full bg-brand-soft font-semibold text-brand-strong', className)}
    >
      {initials(name)}
    </span>
  )
}
