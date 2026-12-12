import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { isSessionValid, useAuthStore } from '@/stores/authStore'

export function ProtectedRoute({ adminOnly = false }: { adminOnly?: boolean }) {
  const { token, expiresAtUtc, user } = useAuthStore()
  const location = useLocation()

  if (!isSessionValid(token, expiresAtUtc) || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (adminOnly && user.systemRole !== 'Admin') return <Navigate to="/" replace />

  return <Outlet />
}
