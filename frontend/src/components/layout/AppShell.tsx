import { useQuery } from '@tanstack/react-query'
import clsx from 'clsx'
import { Bell, ChevronDown, LogOut, Menu, Search, X } from 'lucide-react'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { authApi } from '@/api/auth'
import { notificationsApi } from '@/api/notifications'
import { Avatar } from '@/components/ui/Avatar'
import { Toaster } from '@/components/ui/Toaster'
import { useCurrentUser, useIsAdmin } from '@/hooks/useAuth'
import { systemRoleLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import { useAuthStore } from '@/stores/authStore'

interface NavEntry {
  to: string
  label: string
  end?: boolean
}

export function AppShell() {
  const user = useCurrentUser()
  const isAdmin = useIsAdmin()
  const logout = useAuthStore((s) => s.logout)
  const navigate = useNavigate()
  const location = useLocation()
  const [menuOpen, setMenuOpen] = useState(false)
  const [accountOpen, setAccountOpen] = useState(false)
  const [term, setTerm] = useState('')

  // Keep the stored profile fresh (a role may have changed since the last sign-in).
  const me = useQuery({ queryKey: qk.me, queryFn: authApi.me })
  const setUser = useAuthStore((s) => s.setUser)
  useEffect(() => { if (me.data) setUser(me.data) }, [me.data, setUser])

  // The unread badge refreshes in the background.
  const unread = useQuery({ queryKey: qk.unreadCount, queryFn: notificationsApi.unreadCount, refetchInterval: 60_000 })

  useEffect(() => {
    setMenuOpen(false)
    setAccountOpen(false)
  }, [location.pathname, location.search])

  const main: NavEntry[] = [
    { to: '/', label: 'Board', end: true },
    { to: '/my-tasks', label: 'My tasks' },
    { to: '/projects', label: 'Projects' },
  ]

  const admin: NavEntry[] = [
    { to: '/users', label: 'Users' },
    { to: '/extension-requests', label: 'Extensions' },
    { to: '/reports', label: 'Reports' },
    { to: '/activity', label: 'Activity' },
  ]

  const signOut = () => {
    logout()
    navigate('/login', { replace: true })
  }

  const search = (e: FormEvent) => {
    e.preventDefault()
    const q = term.trim()
    navigate(q ? `/my-tasks?search=${encodeURIComponent(q)}` : '/my-tasks')
    setTerm('')
  }

  const linkClass = (isActive: boolean) =>
    clsx(
      'rounded-[8px] px-2.5 py-1.5 text-[12.5px] font-medium transition-colors',
      isActive ? 'bg-brand-soft text-brand-strong' : 'text-ink-soft hover:bg-shell hover:text-ink',
    )

  const renderLinks = (items: NavEntry[]) =>
    items.map((item) => (
      <NavLink key={item.to} to={item.to} end={item.end} className={({ isActive }) => linkClass(isActive)}>
        {item.label}
      </NavLink>
    ))

  const brand = (
    <NavLink to="/" className="flex shrink-0 items-center gap-2">
      <span className="flex h-6 w-6 items-center justify-center gap-[2px] rounded-[7px] bg-brand">
        <span className="block h-[7px] w-[2.5px] rounded-full bg-white" />
        <span className="block h-[12px] w-[2.5px] rounded-full bg-white" />
        <span className="block h-[9px] w-[2.5px] rounded-full bg-white" />
      </span>
      <span className="font-display text-[16.5px] font-bold tracking-[-0.03em] text-ink">TaskFlow</span>
    </NavLink>
  )

  return (
    <div className="min-h-screen bg-canvas">
      <header className="sticky top-0 z-40 border-b border-line bg-surface">
        <div className="flex h-14 items-center gap-3 px-3 sm:px-4 lg:px-6">
          {brand}

          <nav aria-label="Main" className="ml-2 hidden items-center gap-0.5 md:flex">
            {renderLinks(main)}
            {isAdmin && <span aria-hidden className="mx-2 h-5 w-px bg-line" />}
            {isAdmin && renderLinks(admin)}
          </nav>

          <div className="ml-auto flex items-center gap-2">
            <form onSubmit={search} className="hidden lg:block">
              <label className="flex h-[34px] w-[230px] items-center gap-2 rounded-[9px] border border-line bg-[#fbfbfd] px-2.5 focus-within:border-brand">
                <Search className="h-3.5 w-3.5 text-ink-faint" aria-hidden />
                <input
                  value={term}
                  onChange={(e) => setTerm(e.target.value)}
                  placeholder="Search my tasks"
                  aria-label="Search my tasks"
                  className="min-w-0 flex-1 bg-transparent text-[12.5px] text-ink placeholder:text-ink-faint focus:outline-none"
                />
              </label>
            </form>

            <NavLink
              to="/notifications"
              aria-label={unread.data?.count ? `Notifications, ${unread.data.count} unread` : 'Notifications'}
              className="relative flex h-[34px] w-[34px] items-center justify-center rounded-[9px] border border-line text-ink-soft hover:bg-shell hover:text-ink"
            >
              <Bell className="h-[15px] w-[15px]" aria-hidden />
              {!!unread.data?.count && (
                <span className="absolute -right-1 -top-1 rounded-full border-2 border-surface bg-brand px-1 text-[9.5px] font-bold leading-[14px] text-white">
                  {unread.data.count > 99 ? '99+' : unread.data.count}
                </span>
              )}
            </NavLink>

            {user && (
              <div className="relative">
                <button
                  type="button"
                  onClick={() => setAccountOpen((v) => !v)}
                  aria-expanded={accountOpen}
                  aria-haspopup="menu"
                  className="flex h-[34px] items-center gap-2 rounded-[9px] border border-line pl-1 pr-2 hover:bg-shell"
                >
                  <Avatar name={user.fullName} size={24} />
                  <span className="hidden text-[12.5px] font-medium text-ink sm:block">{user.fullName.split(' ')[0]}</span>
                  <ChevronDown className="h-3.5 w-3.5 text-ink-faint" aria-hidden />
                </button>

                {accountOpen && (
                  <>
                    <div className="fixed inset-0 z-10" onClick={() => setAccountOpen(false)} aria-hidden />
                    <div role="menu" className="anim-sheet absolute right-0 z-20 mt-1.5 w-56 rounded-[12px] border border-line bg-surface p-1.5 shadow-[var(--shadow-pop)]">
                      <div className="px-2 py-2">
                        <p className="truncate text-[12.5px] font-semibold text-ink">{user.fullName}</p>
                        <p className="truncate text-[11.5px] text-ink-faint">{systemRoleLabel[user.systemRole]} · {user.email}</p>
                      </div>
                      <div className="my-1 h-px bg-line-soft" />
                      <NavLink to="/notifications" className="flex items-center gap-2 rounded-[7px] px-2 py-1.5 text-[12.5px] text-ink-soft hover:bg-shell hover:text-ink">
                        <Bell className="h-3.5 w-3.5" aria-hidden /> Notifications
                      </NavLink>
                      <button type="button" onClick={signOut} className="flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left text-[12.5px] text-ink-soft hover:bg-shell hover:text-ink">
                        <LogOut className="h-3.5 w-3.5" aria-hidden /> Sign out
                      </button>
                    </div>
                  </>
                )}
              </div>
            )}

            <button
              type="button"
              aria-label="Open menu"
              onClick={() => setMenuOpen(true)}
              className="flex h-[34px] w-[34px] items-center justify-center rounded-[9px] border border-line text-ink-soft md:hidden"
            >
              <Menu className="h-4 w-4" />
            </button>
          </div>
        </div>
      </header>

      {menuOpen && (
        <div className="anim-fade fixed inset-0 z-50 bg-ink/45 md:hidden" onClick={() => setMenuOpen(false)}>
          <nav
            aria-label="Main"
            onClick={(e) => e.stopPropagation()}
            className="anim-panel ml-auto flex h-full w-64 flex-col gap-1 bg-surface p-3"
          >
            <div className="mb-2 flex items-center justify-between">
              {brand}
              <button aria-label="Close menu" onClick={() => setMenuOpen(false)} className="rounded-[7px] p-1.5 text-ink-faint">
                <X className="h-4 w-4" />
              </button>
            </div>
            {[...main, ...(isAdmin ? admin : [])].map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end} className={({ isActive }) => clsx(linkClass(isActive), 'py-2')}>
                {item.label}
              </NavLink>
            ))}
            <button type="button" onClick={signOut} className="mt-auto rounded-[8px] px-2.5 py-2 text-left text-[12.5px] font-medium text-ink-soft hover:bg-shell">
              Sign out
            </button>
          </nav>
        </div>
      )}

      <main className={clsx(location.pathname.startsWith('/tasks/') ? 'h-[calc(100vh-3.5rem)] overflow-hidden' : 'mx-auto w-full max-w-[1380px] px-3 py-4 sm:px-5 lg:px-6 lg:py-5')}>
        <Outlet />
      </main>

      <Toaster />
    </div>
  )
}
