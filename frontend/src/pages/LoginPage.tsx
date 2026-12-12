import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { authApi } from '@/api/auth'
import { Button } from '@/components/ui/Button'
import { Field, TextInput } from '@/components/ui/Field'
import { LifecycleStrip } from '@/components/tasks/LifecycleStrip'
import { getErrorMessage } from '@/lib/errors'
import { isSessionValid, useAuthStore } from '@/stores/authStore'
import type { LoginRequest } from '@/types/auth/LoginRequest'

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
    <div className="grid min-h-screen lg:grid-cols-[1.1fr_1fr]">
      <section className="hidden flex-col justify-between bg-rail p-12 text-white lg:flex">
        <div className="flex items-center gap-2.5">
          <svg viewBox="0 0 32 32" className="h-8 w-8" aria-hidden>
            <g fill="none" stroke="var(--color-rail-accent)" strokeWidth="2.8" strokeLinecap="round">
              <path d="M6 10h10" /><path d="M6 16h15" /><path d="M6 22h20" />
            </g>
          </svg>
          <span className="font-display text-2xl font-semibold tracking-tight">TaskFlow</span>
        </div>

        <div className="max-w-xl">
          <h1 className="max-w-md text-[2.1rem] leading-[2.5rem] text-white">Every task has a clear next step and an owner.</h1>
          <p className="mt-4 text-rail-text">
            Assign work, follow it through review, and see what is late before it becomes a problem.
          </p>
          <div className="mt-10 overflow-x-auto rounded-panel bg-surface px-6 py-5 text-ink">
            <LifecycleStrip status="UnderReview" />
          </div>
        </div>

        <p className="text-[13px] text-rail-text/70">Internal workspace. Sign in with the account your administrator created for you.</p>
      </section>

      <section className="flex items-center justify-center px-6 py-12">
        <form onSubmit={handleSubmit(onSubmit)} className="w-full max-w-sm" noValidate>
          <h1 className="mb-1">Sign in</h1>
          <p className="mb-8 text-sm text-ink-soft">Use your work email and password.</p>

          <div className="flex flex-col gap-4">
            <Field label="Email" htmlFor="email" error={formState.errors.email?.message}>
              <TextInput
                id="email"
                type="email"
                autoComplete="username"
                invalid={!!formState.errors.email}
                {...register('email', { required: 'Enter your email.' })}
              />
            </Field>
            <Field label="Password" htmlFor="password" error={formState.errors.password?.message}>
              <TextInput
                id="password"
                type="password"
                autoComplete="current-password"
                invalid={!!formState.errors.password}
                {...register('password', { required: 'Enter your password.' })}
              />
            </Field>

            {error && <p role="alert" className="rounded-control bg-danger-soft px-3 py-2 text-sm text-danger">{error}</p>}

            <Button type="submit" loading={formState.isSubmitting} className="mt-2 w-full">Sign in</Button>
          </div>
        </form>
      </section>
    </div>
  )
}
