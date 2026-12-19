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

/** Segmented control: the whole set of views stays visible, the current one reads as a raised tab. */
export function Tabs({ items, active, onChange }: TabsProps) {
  return (
    <div role="tablist" className="inline-flex max-w-full items-center gap-0.5 overflow-x-auto rounded-[10px] bg-shell p-[3px]">
      {items.map((item) => (
        <button
          key={item.id}
          role="tab"
          aria-selected={active === item.id}
          onClick={() => onChange(item.id)}
          className={clsx(
            'flex items-center gap-1.5 whitespace-nowrap rounded-[7px] px-3 py-1.5 text-[12.5px] font-medium transition-colors',
            active === item.id ? 'bg-surface text-ink shadow-[0_1px_2px_rgba(16,24,40,0.08)]' : 'text-ink-faint hover:text-ink',
          )}
        >
          {item.label}
          {!!item.badge && (
            <span className="rounded-full bg-st-review px-1.5 text-[10px] font-bold leading-4 text-white">{item.badge}</span>
          )}
        </button>
      ))}
    </div>
  )
}
