import type { ReactNode } from 'react'

interface SectionProps {
  title: string
  description?: string
  actions?: ReactNode
  children: ReactNode
}

/** A titled block separated by whitespace and one hairline: no boxes inside boxes. */
export function Section({ title, description, actions, children }: SectionProps) {
  return (
    <section className="py-5">
      <div className="mb-3 flex items-end justify-between gap-3">
        <div>
          <h2>{title}</h2>
          {description && <p className="text-sm text-ink-soft">{description}</p>}
        </div>
        {actions}
      </div>
      {children}
    </section>
  )
}
