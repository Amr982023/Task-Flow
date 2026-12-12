import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { User } from '@/types/users/User'

interface AuthState {
  token: string | null
  expiresAtUtc: string | null
  user: User | null
  setSession: (token: string, expiresAtUtc: string, user: User) => void
  setUser: (user: User) => void
  logout: () => void
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      token: null,
      expiresAtUtc: null,
      user: null,
      setSession: (token, expiresAtUtc, user) => set({ token, expiresAtUtc, user }),
      setUser: (user) => set({ user }),
      logout: () => set({ token: null, expiresAtUtc: null, user: null }),
    }),
    { name: 'taskflow-auth' },
  ),
)

export function isSessionValid(token: string | null, expiresAtUtc: string | null): boolean {
  if (!token || !expiresAtUtc) return false
  const expiry = new Date(/Z$|[+-]\d{2}:\d{2}$/.test(expiresAtUtc) ? expiresAtUtc : `${expiresAtUtc}Z`).getTime()
  return expiry > Date.now()
}
