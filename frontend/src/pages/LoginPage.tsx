import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { authApi } from '@/api/auth'
import { Button } from '@/components/ui/Button'
import { Field, TextInput } from '@/components/ui/Field'
import { getErrorMessage } from '@/lib/errors'
import { isSessionValid, useAuthStore } from '@/stores/authStore'
import type { LoginRequest } from '@/types/auth/LoginRequest'

const columns = [
  { label: 'In progress', tone: '#2e90fa', cards: ['Pricing page migration', 'Checkout error states'] },
  { label: 'Under review', tone: '#f79009', cards: ['Homepage hero assets', 'Plan comparison table'] },
  { label: 'Completed', tone: '#12b76a', cards: ['Design tokens'] },
]

export function LoginPage() {
  const { token, expiresAtUtc, setSession } = useAuthStore()
  const navigate = useNavigate()
  const location = useLocation()
  const [error, setError] = useState<string | null>(null)
  const { register, handleSubmit, formState } = useForm<LoginRequest>()

  if (isSessionValid(token, expiresAtUtc)) return <Navigate to="/" replace />

  const onSubmit = async (values: LoginRequest) => {
    setError(null)
    try {
      const response = await authApi.login(values)
      setSession(response.accessToken, response.expiresAtUtc, response.user)
      navigate((location.state as { from?: string } | null)?.from ?? '/', { replace: true })
    } catch (e) {
      setError(getErrorMessage(e))
    }
  }

  return (
    <div className="grid min-h-screen lg:grid-cols-[1.05fr_1fr]">
      <section className="relative hidden flex-col justify-between overflow-hidden bg-brand p-10 text-white lg:flex">
        <div aria-hidden className="pointer-events-none absolute -right-24 -top-24 h-72 w-72 rounded-full bg-white/10" />
        <div className="relative flex items-center gap-2.5">
          <span className="flex h-7 w-7 items-center justify-center gap-[2px] rounded-[8px] bg-white/20">
            <span className="block h-[8px] w-[2.5px] rounded-full bg-white" />
            <span className="block h-[13px] w-[2.5px] rounded-full bg-white" />
            <span className="block h-[10px] w-[2.5px] rounded-full bg-white" />
          </span>
          <span className="font-display text-[19px] font-bold tracking-[-0.03em]">TaskFlow</span>
        </div>

        <div className="relative max-w-lg">
          <h1 className="text-[1.85rem] leading-[2.3rem] font-bold text-white">Every task has a clear next step and an owner.</h1>
          <p className="mt-3 text-[13px] leading-relaxed text-white/80">
            Assign work, follow it through review, and see what is late before it becomes a problem.
          </p>

          <div aria-hidden className="mt-8 grid grid-cols-3 gap-2.5">
            {columns.map((col) => (
              <div key={col.label} className="rounded-[11px] bg-white/10 p-2">
                <p className="flex items-center gap-1.5 text-[10.5px] font-semibold text-white/90">
                  <span className="h-[6px] w-[6px] rounded-full" style={{ background: col.tone }} />
                  {col.label}
                </p>
                <div className="mt-1.5 flex flex-col gap-1.5">
                  {col.cards.map((card) => (
                    <div key={card} className="rounded-[7px] bg-white/90 px-1.5 py-1 text-[9.5px] font-medium leading-tight text-ink">
                      {card}
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </div>

        <p className="relative text-[11.5px] text-white/70">Internal workspace. Sign in with the account your administrator created for you.</p>
      </section>

      <section className="flex items-center justify-center px-5 py-12">
        <form onSubmit={handleSubmit(onSubmit)} className="w-full max-w-[340px]" noValidate>
          <div className="mb-6 flex items-center gap-2 lg:hidden">
            <span className="flex h-6 w-6 items-center justify-center gap-[2px] rounded-[7px] bg-brand">
              <span className="block h-[7px] w-[2.5px] rounded-full bg-white" />
              <span className="block h-[12px] w-[2.5px] rounded-full bg-white" />
              <span className="block h-[9px] w-[2.5px] rounded-full bg-white" />
            </span>
            <span className="font-display text-[16.5px] font-bold tracking-[-0.03em] text-ink">TaskFlow</span>
          </div>

          <h1 className="mb-1 text-[22px]">Sign in</h1>
          <p className="mb-6 text-[12.5px] text-ink-soft">Use your work email and password.</p>

          <div className="flex flex-col gap-3.5">
            <Field label="Email" htmlFor="email" error={formState.errors.email?.message}>
              <TextInput id="email" type="email" autoComplete="username" invalid={!!formState.errors.email} {...register('email', { required: 'Enter your email.' })} />
            </Field>
            <Field label="Password" htmlFor="password" error={formState.errors.password?.message}>
              <TextInput id="password" type="password" autoComplete="current-password" invalid={!!formState.errors.password} {...register('password', { required: 'Enter your password.' })} />
            </Field>

            {error && <p role="alert" className="rounded-[9px] border border-danger/25 bg-danger-soft px-3 py-2 text-[12px] text-danger">{error}</p>}

            <Button type="submit" loading={formState.isSubmitting} className="mt-1 w-full">Sign in</Button>
          </div>
        </form>
      </section>
    </div>
  )
}
