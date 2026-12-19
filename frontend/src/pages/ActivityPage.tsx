import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { activityApi } from '@/api/activity'
import { ActivityList } from '@/components/projects/ActivityList'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Select, TextInput } from '@/components/ui/Field'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { activityActionLabel, allActivityActions } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { ActivityAction } from '@/types/enums/ActivityAction'

export function ActivityPage() {
  const [action, setAction] = useState<ActivityAction | ''>('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [pageNumber, setPageNumber] = useState(1)

  const params = {
    action: action || undefined,
    from: from ? new Date(from).toISOString() : undefined,
    to: to ? new Date(`${to}T23:59:59`).toISOString() : undefined,
    pageNumber,
    pageSize: 25,
  }
  const query = useQuery({ queryKey: qk.activity(params), queryFn: () => activityApi.search(params) })

  return (
    <>
      <PageHeader title="Activity log" description="Membership and role changes, reviews, cancellations, deletions and other important actions, kept for auditing." />

      <div className="mb-3 flex flex-wrap items-end gap-3">
        <Select className="max-w-52" value={action} onChange={(e) => { setAction(e.target.value as ActivityAction | ''); setPageNumber(1) }} aria-label="Filter by action">
          <option value="">All actions</option>
          {allActivityActions.map((a) => <option key={a} value={a}>{activityActionLabel[a]}</option>)}
        </Select>
        <label className="text-[12px] text-ink-soft">From <TextInput type="date" className="mt-1 w-36" value={from} onChange={(e) => { setFrom(e.target.value); setPageNumber(1) }} /></label>
        <label className="text-[12px] text-ink-soft">To <TextInput type="date" className="mt-1 w-36" value={to} onChange={(e) => { setTo(e.target.value); setPageNumber(1) }} /></label>
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (
        <Section flush>
          <div className="px-4 py-1.5">
            <ActivityList items={query.data.items} />
          </div>
          <div className="px-4 pb-3"><Pagination page={query.data} onChange={setPageNumber} /></div>
        </Section>
      )}
    </>
  )
}
