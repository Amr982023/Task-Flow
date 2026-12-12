import clsx from 'clsx'
import { CheckCircle2, Info, XCircle, X } from 'lucide-react'
import { useToastStore } from '@/stores/toastStore'

const icons = { success: CheckCircle2, error: XCircle, info: Info }
const tones = {
  success: 'border-st-done/40 bg-ok-soft text-[#1d5c39]',
  error: 'border-danger/40 bg-danger-soft text-danger',
  info: 'border-line bg-surface text-ink',
}

export function Toaster() {
  const toasts = useToastStore((s) => s.toasts)
  const dismiss = useToastStore((s) => s.dismiss)

  return (
    <div aria-live="polite" className="pointer-events-none fixed bottom-4 right-4 z-[60] flex w-[min(24rem,calc(100vw-2rem))] flex-col gap-2">
      {toasts.map((t) => {
        const Icon = icons[t.kind]
        return (
          <div key={t.id} role="status" className={clsx('anim-sheet pointer-events-auto flex items-start gap-2 rounded-panel border px-3 py-2.5 text-sm shadow-md', tones[t.kind])}>
            <Icon className="mt-0.5 h-4 w-4 shrink-0" aria-hidden />
            <p className="flex-1">{t.message}</p>
            <button aria-label="Dismiss" onClick={() => dismiss(t.id)} className="opacity-60 hover:opacity-100">
              <X className="h-4 w-4" />
            </button>
          </div>
        )
      })}
    </div>
  )
}
