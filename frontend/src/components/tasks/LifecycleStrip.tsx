import clsx from 'clsx'
import { lifecycleSteps, taskStatusLabel } from '@/lib/labels'
import type { ProjectTaskStatus } from '@/types/enums/ProjectTaskStatus'

/** Where the task is on its way from "Created" to "Completed". */
export function LifecycleStrip({ status }: { status: ProjectTaskStatus }) {
  const current = lifecycleSteps.indexOf(status)
  const cancelled = status === 'Cancelled'

  return (
    <ol className="flex w-full min-w-[30rem] items-start" aria-label="Task lifecycle">
      {lifecycleSteps.map((step, index) => {
        const done = !cancelled && index < current
        const isCurrent = !cancelled && index === current
        const isLast = index === lifecycleSteps.length - 1
        const atEnd = isCurrent && step === 'Completed'

        return (
          <li key={step} className="relative flex flex-1 flex-col items-start" aria-current={isCurrent ? 'step' : undefined}>
            {!isLast && (
              <span
                aria-hidden
                className={clsx('absolute left-3 top-[9px] h-[2px] w-full', done ? 'bg-brand' : 'bg-line')}
              />
            )}
            <span
              aria-hidden
              className={clsx(
                'relative z-10 flex h-5 w-5 items-center justify-center rounded-full border-2',
                done && 'border-brand bg-brand',
                isCurrent && !atEnd && 'border-brand bg-surface ring-4 ring-brand/15',
                atEnd && 'border-st-done bg-st-done',
                !done && !isCurrent && 'border-line bg-surface',
                cancelled && 'opacity-60',
              )}
            >
              {(done || atEnd) && (
                <svg viewBox="0 0 12 12" className="h-2.5 w-2.5 text-white" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M2.5 6.5l2.2 2.2L9.5 3.8" />
                </svg>
              )}
              {isCurrent && !atEnd && <span className="h-1.5 w-1.5 rounded-full bg-brand" />}
            </span>
            <span
              className={clsx(
                'mt-2 text-[13px]',
                isCurrent ? 'font-semibold text-ink' : done ? 'text-ink-soft' : 'text-ink-faint',
              )}
            >
              {taskStatusLabel[step]}
            </span>
          </li>
        )
      })}
    </ol>
  )
}
