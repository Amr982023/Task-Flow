import clsx from 'clsx'
import type { ButtonHTMLAttributes } from 'react'
import { Loader2 } from 'lucide-react'

type Variant = 'primary' | 'secondary' | 'ghost' | 'danger'
type Size = 'sm' | 'md'

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant
  size?: Size
  loading?: boolean
}

const variants: Record<Variant, string> = {
  primary: 'bg-brand text-white shadow-[0_1px_2px_rgba(81,69,214,0.35)] hover:bg-brand-strong',
  secondary: 'border border-line bg-surface text-ink hover:bg-shell',
  ghost: 'text-ink-soft hover:bg-shell hover:text-ink',
  danger: 'bg-danger text-white hover:bg-[#b42318]',
}

const sizes: Record<Size, string> = {
  sm: 'h-7 rounded-[7px] px-2.5 text-[12px]',
  md: 'h-9 rounded-[9px] px-3.5 text-[13px]',
}

export function Button({ variant = 'primary', size = 'md', loading, disabled, className, children, type = 'button', ...rest }: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled || loading}
      className={clsx(
        'inline-flex shrink-0 items-center justify-center gap-1.5 font-semibold transition-colors',
        'disabled:pointer-events-none disabled:opacity-50',
        variants[variant],
        sizes[size],
        className,
      )}
      {...rest}
    >
      {loading && <Loader2 className="h-3.5 w-3.5 animate-spin" aria-hidden />}
      {children}
    </button>
  )
}
