import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { projectsApi } from '@/api/projects'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { useAction } from '@/hooks/useAction'
import { formatDate, formatRelative } from '@/lib/format'
import { qk } from '@/lib/queryKeys'
import type { ExtensionRequest } from '@/types/projects/ExtensionRequest'

export function ExtensionRequestsPage() {
  const [pageNumber, setPageNumber] = useState(1)
  const [decision, setDecision] = useState<{ request: ExtensionRequest; approve: boolean } | null>(null)
  const query = useQuery({ queryKey: [...qk.pendingExtensions, pageNumber], queryFn: () => projectsApi.pendingExtensions(pageNumber) })

  const decide = useAction(
    (v: { request: ExtensionRequest; approve: boolean; reason: string }) => {
      const body = { decisionReason: v.reason || null, rowVersion: v.request.rowVersion }
      return v.approve ? projectsApi.approveExtension(v.request.id, body) : projectsApi.rejectExtension(v.request.id, body)
    },
    { success: 'Decision recorded.', invalidate: [['extensions'], ['project']], onSuccess: () => setDecision(null) },
  )

  return (
    <>
      <PageHeader title="Extension requests" description="Project Managers ask for more time here. Both the request and your decision are written to the activity log." />

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <EmptyState title="Nothing waiting for a decision" description="When a Project Manager requests a new end date it shows up here." />
      ) : (
        <>
          <ul className="divide-y divide-line-soft">
            {query.data.items.map((r) => (
              <li key={r.id} className="py-4">
                <p className="text-sm">
                  <span className="font-medium">{r.requestedByName}</span> wants to move the end date to <span className="font-medium">{formatDate(r.proposedEndDate)}</span>
                  <span className="text-ink-faint"> · {formatRelative(r.requestedAt)}</span>
                </p>
                <p className="mt-1 max-w-prose text-sm text-ink-soft">“{r.reason}”</p>
                <div className="mt-3 flex flex-wrap gap-2">
                  <Button size="sm" onClick={() => setDecision({ request: r, approve: true })}>Approve</Button>
                  <Button size="sm" variant="secondary" onClick={() => setDecision({ request: r, approve: false })}>Reject</Button>
                  <Link to={`/projects/${r.projectId}`} className="ml-2 self-center text-sm text-brand hover:underline">Open project</Link>
                </div>
              </li>
            ))}
          </ul>
          <Pagination page={query.data} onChange={setPageNumber} />
        </>
      ))}

      <ConfirmDialog
        open={!!decision}
        title={decision?.approve ? 'Approve the extension' : 'Reject the extension'}
        message={decision?.approve ? 'The project end date moves to the proposed date.' : 'The end date stays as it is.'}
        reasonLabel="Note for the Project Manager (optional)"
        reasonOptional
        confirmLabel={decision?.approve ? 'Approve' : 'Reject'}
        danger={decision ? !decision.approve : false}
        loading={decide.isPending}
        onConfirm={(reason) => decision && decide.mutate({ ...decision, reason })}
        onClose={() => setDecision(null)}
      />
    </>
  )
}
