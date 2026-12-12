const dateFormat = new Intl.DateTimeFormat(undefined, { day: 'numeric', month: 'short', year: 'numeric' })
const dateTimeFormat = new Intl.DateTimeFormat(undefined, {
  day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit',
})
const relativeFormat = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' })

/** Backend UTC timestamps arrive without guarantees about the "Z": treat them as UTC. */
function toDate(value: string): Date {
  const hasZone = /([zZ]|[+-]\d{2}:\d{2})$/.test(value)
  return new Date(value.includes('T') && !hasZone ? `${value}Z` : value)
}

export function formatDate(value: string | null | undefined): string {
  if (!value) return '—'
  // "2026-03-01" (a date only) must not shift a day because of the time zone.
  if (/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    const [y, m, d] = value.split('-').map(Number)
    return dateFormat.format(new Date(y, m - 1, d))
  }
  return dateFormat.format(toDate(value))
}

export function formatDateTime(value: string | null | undefined): string {
  return value ? dateTimeFormat.format(toDate(value)) : '—'
}

export function formatRelative(value: string): string {
  const seconds = Math.round((toDate(value).getTime() - Date.now()) / 1000)
  const abs = Math.abs(seconds)
  if (abs < 60) return relativeFormat.format(seconds, 'second')
  if (abs < 3600) return relativeFormat.format(Math.round(seconds / 60), 'minute')
  if (abs < 86400) return relativeFormat.format(Math.round(seconds / 3600), 'hour')
  if (abs < 86400 * 30) return relativeFormat.format(Math.round(seconds / 86400), 'day')
  return formatDate(value)
}

export function formatFileSize(bytes: number | null | undefined): string {
  if (bytes == null) return ''
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

/** <input type="datetime-local"> value -> ISO string (UTC) for the API. */
export function localInputToIso(value: string): string | null {
  return value ? new Date(value).toISOString() : null
}

/** ISO string from the API -> <input type="datetime-local"> value. */
export function isoToLocalInput(value: string | null | undefined): string {
  if (!value) return ''
  const date = toDate(value)
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

export function initials(name: string): string {
  const parts = name.trim().split(/\s+/)
  return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase()
}
