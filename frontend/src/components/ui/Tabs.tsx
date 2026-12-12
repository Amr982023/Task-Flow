import clsx from 'clsx'

export interface TabItem {
  id: string
  label: string
  badge?: number
}

interface TabsProps {
  items: TabItem[]
  active: string
  onChange: (id: string) => void
}

export function Tabs({ items, active, onChange }: TabsProps) {
  return (
    <div role="tablist" className="flex gap-1 overflow-x-auto border-b border-line">
      {items.map((item) => (
        <button
          key={item.id}
          role="tab"
          aria-selected={active === item.id}
          onClick={() => onChange(item.id)}
          className={clsx(
            '-mb-px flex items-center gap-2 whitespace-nowrap border-b-2 px-3 py-2.5 text-sm font-medium transition-colors',
            active === item.id ? 'border-brand text-brand' : 'border-transparent text-ink-soft hover:text-ink',
          )}
        >
          {item.label}
          {!!item.badge && (
            <span className="rounded-full bg-st-review px-1.5 text-[11px] font-semibold leading-5 text-white">{item.badge}</span>
          )}
        </button>
      ))}
    </div>
  )
}
