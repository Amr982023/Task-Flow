import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import clsx from 'clsx'
import { notificationsApi } from '@/api/notifications'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Checkbox } from '@/components/ui/Field'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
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
      <Tabs items={[{ id: 'inbox', label: 'Inbox' }, { id: 'settings', label: 'Settings' }]} active={tab} onChange={setTab} />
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
    <div className="pt-5">
      <div className="mb-3 flex items-center justify-between">
        <Checkbox label="Unread only" checked={unreadOnly} onChange={(e) => { setUnreadOnly(e.target.checked); setPageNumber(1) }} />
        <Button variant="secondary" size="sm" loading={markAll.isPending} onClick={() => markAll.mutate()}>Mark all as read</Button>
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <EmptyState title="You are all caught up" description="New assignments, reviews and reminders will appear here." />
      ) : (
        <>
          <ul className="divide-y divide-line-soft">
            {query.data.items.map((n) => (
              <li key={n.id}>
                <button onClick={() => open(n)} className="flex w-full items-start gap-3 py-3 text-left hover:bg-surface">
                  <span aria-hidden className={clsx('mt-2 h-2 w-2 shrink-0 rounded-full', n.isRead ? 'bg-transparent' : 'bg-brand')} />
                  <span className="min-w-0 flex-1">
                    <span className={clsx('block text-sm', n.isRead ? 'text-ink-soft' : 'font-medium text-ink')}>{n.title}</span>
                    <span className="block text-sm text-ink-soft">{n.message}</span>
                  </span>
                  <span className="shrink-0 text-[13px] text-ink-faint">{formatRelative(n.createdAt)}</span>
                </button>
              </li>
            ))}
          </ul>
          <Pagination page={query.data} onChange={setPageNumber} />
        </>
      ))}
    </div>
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
    <div className="pt-5">
      <p className="mb-3 max-w-prose text-sm text-ink-soft">Choose how you hear about each event. Emails are sent a short while after the event happens.</p>
      <table className="w-full max-w-2xl text-sm">
        <thead>
          <tr className="border-b border-line text-left text-[13px] text-ink-faint">
            <th className="py-2 font-medium">When</th>
            <th className="w-24 py-2 text-center font-medium">In the app</th>
            <th className="w-24 py-2 text-center font-medium">By email</th>
          </tr>
        </thead>
        <tbody>
          {query.data!.map((p) => (
            <tr key={p.type} className="border-b border-line-soft">
              <td className="py-3">{notificationTypeLabel[p.type]}</td>
              <td className="text-center"><input type="checkbox" aria-label={`${notificationTypeLabel[p.type]}: in the app`} className="h-4 w-4 accent-[var(--color-brand)]" checked={p.inAppEnabled} onChange={(e) => change(p.type, 'inAppEnabled', e.target.checked)} /></td>
              <td className="text-center"><input type="checkbox" aria-label={`${notificationTypeLabel[p.type]}: by email`} className="h-4 w-4 accent-[var(--color-brand)]" checked={p.emailEnabled} onChange={(e) => change(p.type, 'emailEnabled', e.target.checked)} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
