import { ChevronLeft, ChevronRight } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import type { PagedResult } from '@/types/common/PagedResult'

interface PaginationProps {
  page: PagedResult<unknown>
  onChange: (pageNumber: number) => void
}

export function Pagination({ page, onChange }: PaginationProps) {
  if (page.totalPages <= 1) return null

  return (
    <nav aria-label="Pagination" className="flex items-center justify-between gap-3 pt-4 text-sm text-ink-soft">
      <span>
        Page {page.pageNumber} of {page.totalPages} · {page.totalCount} items
      </span>
      <div className="flex gap-2">
        <Button variant="secondary" size="sm" disabled={!page.hasPreviousPage} onClick={() => onChange(page.pageNumber - 1)}>
          <ChevronLeft className="h-4 w-4" aria-hidden /> Previous
        </Button>
        <Button variant="secondary" size="sm" disabled={!page.hasNextPage} onClick={() => onChange(page.pageNumber + 1)}>
          Next <ChevronRight className="h-4 w-4" aria-hidden />
        </Button>
      </div>
    </nav>
  )
}
