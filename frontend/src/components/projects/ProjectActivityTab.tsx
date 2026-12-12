import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { activityApi } from '@/api/activity'
import { ActivityList } from '@/components/projects/ActivityList'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Pagination } from '@/components/ui/Pagination'
import { Spinner } from '@/components/ui/Spinner'
import { qk } from '@/lib/queryKeys'

export function ProjectActivityTab({ projectId }: { projectId: number }) {
  const [pageNumber, setPageNumber] = useState(1)
  const params = { projectId, pageNumber, pageSize: 20 }
  const query = useQuery({ queryKey: qk.activity(params), queryFn: () => activityApi.search(params) })

  return (
    <div className="pt-5">
      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (
        <>
          <ActivityList items={query.data.items} />
          <Pagination page={query.data} onChange={setPageNumber} />
        </>
      )}
    </div>
  )
}
