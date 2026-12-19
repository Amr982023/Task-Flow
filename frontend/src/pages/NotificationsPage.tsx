import { useQuery } from '@tanstack/react-query'
import clsx from 'clsx'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { notificationsApi } from '@/api/notifications'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Checkbox } from '@/components/ui/Field'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { Tabs } from '@/components/ui/Tabs'
import { useAction } from '@/hooks/useAction'
import { formatRelative } from '@/lib/format'
import { notificationTypeLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { AppNotification } from '@/types/notifications/AppNotification'
import type { NotificationPreference } from '@/types/notifications/NotificationPreference'

export function NotificationsPage() {
  const [tab, setTab] = useState('inbox')

  return (
    <>
      <PageHeader title="Notifications" description="What changed on the work you are part of." />
      <div className="mb-3.5">
        <Tabs items={[{ id: 'inbox', label: 'Inbox' }, { id: 'settings', label: 'Settings' }]} active={tab} onChange={setTab} />
      </div>
      {tab === 'inbox' ? <Inbox /> : <Settings />}
    </>
  )
}

function Inbox() {
  const navigate = useNavigate()
  const [unreadOnly, setUnreadOnly] = useState(false)
  const [pageNumber, setPageNumber] = useState(1)
  const params = { unreadOnly, pageNumber, pageSize: 20 }
  const query = useQuery({ queryKey: qk.notifications(params), queryFn: () => notificationsApi.list(params) })
  const refresh = [['notifications']]

  const markRead = useAction((id: number) => notificationsApi.markRead(id), { invalidate: refresh })
  const markAll = useAction(() => notificationsApi.markAllRead(), { success: 'All notifications marked as read.', invalidate: refresh })

  const open = (n: AppNotification) => {
    if (!n.isRead) markRead.mutate(n.id)
    if (n.taskId) navigate(`/tasks/${n.taskId}`)
    else if (n.projectId) navigate(`/projects/${n.projectId}`)
  }

  return (
    <Section
      flush
      actions={
        <>
          <Checkbox label="Unread only" checked={unreadOnly} onChange={(e) => { setUnreadOnly(e.target.checked); setPageNumber(1) }} />
          <Button variant="secondary" size="sm" loading={markAll.isPending} onClick={() => markAll.mutate()}>Mark all as read</Button>
        </>
      }
    >
      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <div className="px-4 py-3.5"><EmptyState title="You are all caught up" description="New assignments, reviews and reminders will appear here." /></div>
      ) : (
        <>
          <ul className="divide-y divide-line-soft">
            {query.data.items.map((n) => (
              <li key={n.id}>
                <button onClick={() => open(n)} className="flex w-full items-start gap-3 px-4 py-2.5 text-left hover:bg-[#fbfbfd]">
                  <span aria-hidden className={clsx('mt-1.5 h-1.5 w-1.5 shrink-0 rounded-full', n.isRead ? 'bg-transparent' : 'bg-brand')} />
                  <span className="min-w-0 flex-1">
                    <span className={clsx('block text-[12.5px]', n.isRead ? 'text-ink-soft' : 'font-semibold text-ink')}>{n.title}</span>
                    <span className="block text-[12px] text-ink-soft">{n.message}</span>
                  </span>
                  <span className="shrink-0 text-[11px] text-ink-faint">{formatRelative(n.createdAt)}</span>
                </button>
              </li>
            ))}
          </ul>
          <div className="px-4 pb-3"><Pagination page={query.data} onChange={setPageNumber} /></div>
        </>
      ))}
    </Section>
  )
}

function Settings() {
  const query = useQuery({ queryKey: qk.notificationPrefs, queryFn: notificationsApi.preferences })
  const save = useAction((prefs: NotificationPreference[]) => notificationsApi.updatePreferences(prefs), { success: 'Preferences saved.', invalidate: [qk.notificationPrefs as never] })

  if (query.isLoading) return <Spinner />
  if (query.isError) return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />

  const change = (type: NotificationPreference['type'], field: 'inAppEnabled' | 'emailEnabled', value: boolean) =>
    save.mutate(query.data!.map((p) => (p.type === type ? { ...p, [field]: value } : p)))

  return (
    <Section title="How you hear about things" description="Emails are sent a short while after the event happens." flush>
      <table className="w-full max-w-2xl text-[12.5px]">
        <thead>
          <tr className="border-b border-line-soft text-left text-[11px] font-semibold uppercase tracking-[0.05em] text-ink-faint">
            <th className="px-4 py-2 font-semibold">When</th>
            <th className="w-24 py-2 text-center font-semibold">In the app</th>
            <th className="w-24 py-2 text-center font-semibold">By email</th>
          </tr>
        </thead>
        <tbody>
          {query.data!.map((p) => (
            <tr key={p.type} className="border-b border-line-soft last:border-0">
              <td className="px-4 py-2.5">{notificationTypeLabel[p.type]}</td>
              <td className="text-center"><input type="checkbox" aria-label={`${notificationTypeLabel[p.type]}: in the app`} className="h-3.5 w-3.5 accent-[var(--color-brand)]" checked={p.inAppEnabled} onChange={(e) => change(p.type, 'inAppEnabled', e.target.checked)} /></td>
              <td className="text-center"><input type="checkbox" aria-label={`${notificationTypeLabel[p.type]}: by email`} className="h-3.5 w-3.5 accent-[var(--color-brand)]" checked={p.emailEnabled} onChange={(e) => change(p.type, 'emailEnabled', e.target.checked)} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </Section>
  )
}
