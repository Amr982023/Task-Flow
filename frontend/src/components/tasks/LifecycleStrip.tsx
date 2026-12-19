import clsx from 'clsx'
import { lifecycleSteps, taskStatusLabel } from '@/lib/labels'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

/** Where the task sits on the way from Created to Completed, as a row of pills rather than a diagram. */
export function LifecycleStrip({ status }: { status: ProjectTaskStatus }) {
  const current = lifecycleSteps.indexOf(status)
  const cancelled = status === 'Cancelled'

  return (
    <ol className="flex flex-wrap items-center gap-1.5" aria-label="Task lifecycle">
      {lifecycleSteps.map((step, index) => {
        const done = !cancelled && index < current
        const isCurrent = !cancelled && index === current

        return (
          <li key={step} className="flex items-center gap-1.5">
            {index > 0 && <span aria-hidden className="h-px w-3 bg-line" />}
            <span
              aria-current={isCurrent ? 'step' : undefined}
              className={clsx(
                'pill',
                done || isCurrent ? `st-${step}` : 'bg-shell text-ink-faint',
                isCurrent && 'ring-2 ring-brand/15',
                cancelled && 'opacity-60',
              )}
            >
              <i aria-hidden style={done || isCurrent ? undefined : { background: 'var(--color-st-cancelled)' }} />
              {taskStatusLabel[step]}
            </span>
          </li>
        )
      })}
      {cancelled && (
        <>
          <span aria-hidden className="h-px w-3 bg-line" />
          <span className="pill st-Cancelled"><i aria-hidden />Cancelled</span>
        </>
      )}
    </ol>
  )
}
