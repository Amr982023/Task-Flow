import { useQuery } from '@tanstack/react-query'
import { tasksApi } from '@/api/tasks'
import { StatusBadge } from '@/components/tasks/StatusBadge'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Spinner } from '@/components/ui/Spinner'
import { formatDateTime } from '@/lib/format'
import { qk } from '@/lib/queryKeys'

export function TaskHistoryPanel({ taskId }: { taskId: number }) {
  const query = useQuery({ queryKey: qk.taskHistory(taskId), queryFn: () => tasksApi.history(taskId) })

  if (query.isLoading) return <Spinner />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />
  const h = query.data!

  return (
    <div className="pt-4">
      <ol className="relative ml-2 border-l border-line pl-5">
        {h.statusHistory.map((item) => (
          <li key={item.id} className="relative pb-5 last:pb-0">
            <span aria-hidden className="absolute -left-[26px] top-1.5 h-2 w-2 rounded-full bg-ink-faint" />
            <div className="flex flex-wrap items-center gap-2 text-sm">
              {item.oldStatus && <><StatusBadge status={item.oldStatus} /><span className="text-ink-faint">became</span></>}
              <StatusBadge status={item.newStatus} />
            </div>
            <p className="mt-0.5 text-[13px] text-ink-faint">{item.changedByName} · {formatDateTime(item.changedAt)}</p>
            {item.reason && <p className="mt-0.5 text-sm text-ink-soft">“{item.reason}”</p>}
          </li>
        ))}
      </ol>

      {h.reviews.length > 0 && (
        <>
          <h3 className="mb-2 mt-6">Review decisions</h3>
          <ul className="divide-y divide-line-soft text-sm">
            {h.reviews.map((r) => (
              <li key={r.id} className="py-2">
                <span className={r.decision === 'Approved' ? 'font-medium text-st-done' : 'font-medium text-danger'}>{r.decision}</span>
                <span className="text-ink-soft"> by {r.reviewerName}</span>
                <span className="text-[13px] text-ink-faint"> · {formatDateTime(r.reviewedAt)}</span>
                {r.reason && <p className="text-ink-soft">“{r.reason}”</p>}
              </li>
            ))}
          </ul>
        </>
      )}
    </div>
  )
}
