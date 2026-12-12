import { useAuthStore } from '@/stores/authStore'

export function useCurrentUser() {
  return useAuthStore((s) => s.user)
}

export function useIsAdmin() {
  return useAuthStore((s) => s.user?.systemRole === 'Admin')
}
