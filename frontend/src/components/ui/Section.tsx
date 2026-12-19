import clsx from 'clsx'
import type { ReactNode } from 'react'

interface SectionProps {
  title?: string
  description?: string
  actions?: ReactNode
  children: ReactNode
  className?: string
  /** Drop the body padding, for tables and lists that own their own spacing. */
  flush?: boolean
}

/** A card with an optional header row. The board is made of these, so nothing nests a card in a card. */
export function Section({ title, description, actions, children, className, flush }: SectionProps) {
  const hasHeader = !!title || !!actions

  return (
    <section className={clsx('card', className)}>
      {hasHeader && (
        <div className="flex items-start justify-between gap-3 border-b border-line-soft px-4 py-3">
          <div className="min-w-0">
            {title && <h2 className="truncate text-[13.5px] font-semibold text-ink">{title}</h2>}
            {description && <p className="mt-0.5 text-[12px] leading-snug text-ink-faint">{description}</p>}
          </div>
          {actions && <div className="flex shrink-0 items-center gap-2">{actions}</div>}
        </div>
      )}
      <div className={flush ? '' : 'px-4 py-3.5'}>{children}</div>
    </section>
  )
}
