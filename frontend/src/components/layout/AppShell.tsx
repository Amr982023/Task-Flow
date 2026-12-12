import { useQuery } from '@tanstack/react-query'
import clsx from 'clsx'
import { Bell, FolderKanban, History, LayoutDashboard, ListChecks, LogOut, Menu, CalendarClock, BarChart3, Users, X } from 'lucide-react'
import { useEffect, useState } from 'react'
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
  icon: typeof Bell
  end?: boolean
  badge?: number
}

export function AppShell() {
  const user = useCurrentUser()
  const isAdmin = useIsAdmin()
  const logout = useAuthStore((s) => s.logout)
  const navigate = useNavigate()
  const location = useLocation()
  const [menuOpen, setMenuOpen] = useState(false)

  // Keep the stored profile fresh (a role may have changed since the last sign-in).
  const me = useQuery({ queryKey: qk.me, queryFn: authApi.me })
  const setUser = useAuthStore((s) => s.setUser)
  useEffect(() => { if (me.data) setUser(me.data) }, [me.data, setUser])

  // The unread badge refreshes in the background.
  const unread = useQuery({ queryKey: qk.unreadCount, queryFn: notificationsApi.unreadCount, refetchInterval: 60_000 })

  useEffect(() => setMenuOpen(false), [location.pathname])

  const main: NavEntry[] = [
    { to: '/', label: 'Overview', icon: LayoutDashboard, end: true },
    { to: '/my-tasks', label: 'My tasks', icon: ListChecks },
    { to: '/projects', label: 'Projects', icon: FolderKanban },
    { to: '/notifications', label: 'Notifications', icon: Bell, badge: unread.data?.count },
  ]

  const admin: NavEntry[] = [
    { to: '/users', label: 'Users', icon: Users },
    { to: '/extension-requests', label: 'Extension requests', icon: CalendarClock },
    { to: '/reports', label: 'Reports', icon: BarChart3 },
    { to: '/activity', label: 'Activity log', icon: History },
  ]

  const signOut = () => {
    logout()
    navigate('/login', { replace: true })
  }

  const renderLink = (item: NavEntry) => (
    <NavLink
      key={item.to}
      to={item.to}
      end={item.end}
      className={({ isActive }) =>
        clsx(
          'flex items-center gap-3 rounded-control px-3 py-2 text-sm transition-colors',
          isActive ? 'bg-rail-line text-white' : 'text-rail-text hover:bg-rail-line/60 hover:text-white',
        )
      }
    >
      <item.icon className="h-4 w-4 shrink-0" aria-hidden />
      <span className="flex-1">{item.label}</span>
      {!!item.badge && (
        <span className="rounded-full bg-rail-accent px-1.5 text-[11px] font-semibold leading-5 text-rail">{item.badge}</span>
      )}
    </NavLink>
  )

  const sidebar = (
    <div className="flex h-full flex-col bg-rail px-3 py-4">
      <div className="mb-6 flex items-center gap-2.5 px-3">
        <svg viewBox="0 0 32 32" className="h-7 w-7" aria-hidden>
          <g fill="none" stroke="var(--color-rail-accent)" strokeWidth="2.8" strokeLinecap="round">
            <path d="M6 10h10" /><path d="M6 16h15" /><path d="M6 22h20" />
          </g>
        </svg>
        <span className="font-display text-lg font-semibold tracking-tight text-white">TaskFlow</span>
      </div>

      <nav className="flex flex-1 flex-col gap-1" aria-label="Main">
        {main.map(renderLink)}
        {isAdmin && (
          <>
            <p className="mb-1 mt-5 px-3 text-[13px] text-rail-text/60">Administration</p>
            {admin.map(renderLink)}
          </>
        )}
      </nav>

      {user && (
        <div className="mt-4 flex items-center gap-3 border-t border-rail-line px-3 pt-4">
          <Avatar name={user.fullName} size={32} />
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm text-white">{user.fullName}</p>
            <p className="truncate text-[13px] text-rail-text/70">{systemRoleLabel[user.systemRole]}</p>
          </div>
          <button onClick={signOut} aria-label="Sign out" title="Sign out" className="rounded-control p-2 text-rail-text hover:bg-rail-line hover:text-white">
            <LogOut className="h-4 w-4" />
          </button>
        </div>
      )}
    </div>
  )

  return (
    <div className="min-h-screen lg:grid lg:grid-cols-[15rem_1fr]">
      <aside className="sticky top-0 hidden h-screen lg:block">{sidebar}</aside>

      <div className="flex items-center justify-between bg-rail px-4 py-3 lg:hidden">
        <span className="font-display text-lg font-semibold text-white">TaskFlow</span>
        <button aria-label="Open menu" onClick={() => setMenuOpen(true)} className="rounded-control p-2 text-white hover:bg-rail-line">
          <Menu className="h-5 w-5" />
        </button>
      </div>

      {menuOpen && (
        <div className="anim-fade fixed inset-0 z-40 bg-ink/50 lg:hidden" onClick={() => setMenuOpen(false)}>
          <aside className="anim-drawer h-full w-64" onClick={(e) => e.stopPropagation()}>
            <button aria-label="Close menu" onClick={() => setMenuOpen(false)} className="absolute right-3 top-3 z-10 rounded-control p-2 text-white">
              <X className="h-5 w-5" />
            </button>
            {sidebar}
          </aside>
        </div>
      )}

      <main className="min-w-0 px-4 py-6 sm:px-8 lg:px-10 lg:py-8">
        <div className="mx-auto max-w-6xl">
          <Outlet />
        </div>
      </main>

      <Toaster />
    </div>
  )
}
