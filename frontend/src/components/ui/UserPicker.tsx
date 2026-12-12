import { useQuery } from '@tanstack/react-query'
import { X } from 'lucide-react'
import { useState } from 'react'
import { usersApi } from '@/api/users'
import { Avatar } from '@/components/ui/Avatar'
import { TextInput } from '@/components/ui/Field'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { qk } from '@/lib/queryKeys'
import type { UserSummary } from '@/types/users/UserSummary'

interface UserPickerProps {
  value: UserSummary | null
  onChange: (user: UserSummary | null) => void
  exclude?: number[]
  placeholder?: string
}

/** Search the company's users by name or email and pick one. */
export function UserPicker({ value, onChange, exclude = [], placeholder = 'Search by name or email' }: UserPickerProps) {
  const [search, setSearch] = useState('')
  const debounced = useDebouncedValue(search)
  const results = useQuery({
    queryKey: qk.usersLookup(debounced),
    queryFn: () => usersApi.lookup(debounced),
    enabled: !value,
  })

  if (value) {
    return (
      <div className="flex items-center gap-2 rounded-control border border-line bg-surface px-3 py-2">
        <Avatar name={value.fullName} size={24} />
        <span className="flex-1 truncate text-sm">{value.fullName}</span>
        <span className="hidden truncate text-[13px] text-ink-faint sm:block">{value.email}</span>
        <button type="button" aria-label="Clear selection" onClick={() => onChange(null)} className="text-ink-faint hover:text-ink">
          <X className="h-4 w-4" />
        </button>
      </div>
    )
  }

  const options = (results.data ?? []).filter((u) => !exclude.includes(u.id))

  return (
    <div>
      <TextInput value={search} onChange={(e) => setSearch(e.target.value)} placeholder={placeholder} />
      <ul className="mt-1 max-h-44 overflow-y-auto rounded-control border border-line bg-surface">
        {results.isLoading && <li className="px-3 py-2 text-[13px] text-ink-faint">Searching…</li>}
        {!results.isLoading && options.length === 0 && <li className="px-3 py-2 text-[13px] text-ink-faint">No matching users.</li>}
        {options.map((u) => (
          <li key={u.id}>
            <button type="button" onClick={() => onChange(u)} className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm hover:bg-canvas">
              <Avatar name={u.fullName} size={24} />
              <span className="flex-1 truncate">{u.fullName}</span>
              <span className="truncate text-[13px] text-ink-faint">{u.email}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  )
}
