import clsx from 'clsx'
import { forwardRef } from 'react'
import type { InputHTMLAttributes, ReactNode, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react'

const control =
  'w-full rounded-control border border-line bg-surface px-3 text-sm text-ink placeholder:text-ink-faint ' +
  'transition-colors hover:border-ink-faint focus:border-brand focus:outline-none focus:ring-2 focus:ring-brand/20 ' +
  'disabled:bg-canvas disabled:text-ink-faint'

interface FieldProps {
  label: string
  error?: string
  hint?: string
  htmlFor?: string
  children: ReactNode
  className?: string
}

/** Label + control + message. The error replaces the hint, so the field never shows two lines of help. */
export function Field({ label, error, hint, htmlFor, children, className }: FieldProps) {
  return (
    <div className={clsx('flex flex-col gap-1.5', className)}>
      <label htmlFor={htmlFor} className="text-[13px] font-medium text-ink">
        {label}
      </label>
      {children}
      {error ? (
        <p role="alert" className="text-[13px] text-danger">{error}</p>
      ) : hint ? (
        <p className="text-[13px] text-ink-faint">{hint}</p>
      ) : null}
    </div>
  )
}

export const TextInput = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement> & { invalid?: boolean }>(
  function TextInput({ className, invalid, ...rest }, ref) {
    return <input ref={ref} className={clsx(control, 'h-10', invalid && 'border-danger', className)} {...rest} />
  },
)

export const TextArea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement> & { invalid?: boolean }>(
  function TextArea({ className, invalid, rows = 4, ...rest }, ref) {
    return <textarea ref={ref} rows={rows} className={clsx(control, 'py-2 leading-relaxed', invalid && 'border-danger', className)} {...rest} />
  },
)

export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement> & { invalid?: boolean }>(
  function Select({ className, invalid, children, ...rest }, ref) {
    return (
      <select ref={ref} className={clsx(control, 'h-10 pr-8', invalid && 'border-danger', className)} {...rest}>
        {children}
      </select>
    )
  },
)

export const Checkbox = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement> & { label: string }>(
  function Checkbox({ label, className, ...rest }, ref) {
    return (
      <label className={clsx('flex cursor-pointer items-center gap-2 text-sm text-ink', className)}>
        <input ref={ref} type="checkbox" className="h-4 w-4 rounded-[4px] border-line accent-[var(--color-brand)]" {...rest} />
        {label}
      </label>
    )
  },
)
