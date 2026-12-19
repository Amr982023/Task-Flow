import clsx from 'clsx'
import { Link } from 'react-router-dom'

type Tone = 'brand' | 'progress' | 'review' | 'danger' | 'ok' | 'created'

const dots: Record<Tone, string> = {
  brand: 'var(--color-brand)',
  progress: 'var(--color-st-progress)',
  review: 'var(--color-st-review)',
  danger: 'var(--color-danger)',
  ok: 'var(--color-st-done)',
  created: 'var(--color-st-created)',
}

interface KpiTileProps {
  label: string
  value: number | string
  note?: string
  tone?: Tone
  to?: string
}

/** One number that matters right now, with the line that explains it. */
export function KpiTile({ label, value, note, tone = 'brand', to }: KpiTileProps) {
  const body = (
    <>
      <p className="flex items-center gap-1.5 text-[11px] font-semibold text-ink-soft">
        <span aria-hidden className="h-1.5 w-1.5 rounded-full" style={{ background: dots[tone] }} />
        {label}
      </p>
      <p className="num mt-1.5 text-[26px] font-semibold leading-none text-ink">{value}</p>
      {note && <p className={clsx('mt-1.5 text-[11.5px]', tone === 'danger' ? 'font-medium text-danger' : 'text-ink-faint')}>{note}</p>}
    </>
  )

  if (to) {
    return (
      <Link to={to} className="card block px-3.5 py-3 transition-colors hover:border-[#d0d5dd]">
        {body}
      </Link>
    )
  }

  return <div className="card px-3.5 py-3">{body}</div>
}
