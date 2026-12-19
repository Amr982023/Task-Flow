import { useQuery } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { usersApi } from '@/api/users'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Field, Select, TextInput } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { PageHeader } from '@/components/ui/PageHeader'
import { Pagination } from '@/components/ui/Pagination'
import { Section } from '@/components/ui/Section'
import { Spinner } from '@/components/ui/Spinner'
import { useAction } from '@/hooks/useAction'
import { useCurrentUser } from '@/hooks/useAuth'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { useIdempotencyKey } from '@/hooks/useIdempotencyKey'
import { systemRoleLabel } from '@/lib/labels'
import { qk } from '@/lib/queryKeys'
import type { SystemRole } from '@/types/enums/SystemRole'
import type { User } from '@/types/users/User'

interface CreateForm {
  fullName: string
  email: string
  password: string
  phone: string
  systemRole: SystemRole
}

export function UsersPage() {
  const me = useCurrentUser()
  const [search, setSearch] = useState('')
  const [activeFilter, setActiveFilter] = useState('')
  const [pageNumber, setPageNumber] = useState(1)
  const [creating, setCreating] = useState(false)
  const [editing, setEditing] = useState<User | null>(null)
  const debounced = useDebouncedValue(search)

  const params = { search: debounced || undefined, isActive: activeFilter === '' ? undefined : activeFilter === 'true', pageNumber, pageSize: 20 }
  const query = useQuery({ queryKey: qk.users(params), queryFn: () => usersApi.search(params) })
  const refresh = [['users']]

  const setActive = useAction((v: { user: User; isActive: boolean }) => usersApi.setActive(v.user.id, { isActive: v.isActive, rowVersion: v.user.rowVersion }), {
    success: 'User updated.', invalidate: refresh,
  })
  const changeRole = useAction((v: { user: User; role: SystemRole }) => usersApi.changeSystemRole(v.user.id, { systemRole: v.role, rowVersion: v.user.rowVersion }), {
    success: 'Role updated.', invalidate: refresh,
  })

  return (
    <>
      <PageHeader
        title="Users"
        description="People who can sign in. Project roles are set inside each project."
        actions={<Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" aria-hidden /> New user</Button>}
      />

      <div className="mb-3 flex flex-wrap items-center gap-2">
        <TextInput className="max-w-64" placeholder="Search by name or email" value={search} onChange={(e) => { setSearch(e.target.value); setPageNumber(1) }} aria-label="Search users" />
        <Select className="max-w-40" value={activeFilter} onChange={(e) => { setActiveFilter(e.target.value); setPageNumber(1) }} aria-label="Filter by status">
          <option value="">All accounts</option><option value="true">Active</option><option value="false">Deactivated</option>
        </Select>
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (query.data.items.length === 0 ? (
        <EmptyState title="No users found" description="Try a different search, or create the account the person will sign in with." />
      ) : (
        <Section flush>
          <ul className="divide-y divide-line-soft">
            {query.data.items.map((u) => (
              <li key={u.id} className="flex flex-wrap items-center gap-3 px-4 py-2.5">
                <Avatar name={u.fullName} size={32} />
                <div className="min-w-0 flex-1">
                  <p className={u.isActive ? 'truncate text-[12.5px] font-medium' : 'truncate text-[12.5px] font-medium text-ink-faint'}>{u.fullName}{!u.isActive && ' (deactivated)'}</p>
                  <p className="truncate text-[11.5px] text-ink-faint">{u.email}{u.phone ? ` · ${u.phone}` : ''}</p>
                </div>
                <div className="w-40 shrink-0">
                  <Select aria-label={`System role of ${u.fullName}`} value={u.systemRole} disabled={u.id === me?.id} onChange={(e) => changeRole.mutate({ user: u, role: e.target.value as SystemRole })}>
                    {(Object.keys(systemRoleLabel) as SystemRole[]).map((r) => <option key={r} value={r}>{systemRoleLabel[r]}</option>)}
                  </Select>
                </div>
                <Button variant="secondary" size="sm" onClick={() => setEditing(u)}>Edit</Button>
                <Button variant="ghost" size="sm" disabled={u.id === me?.id && u.isActive} onClick={() => setActive.mutate({ user: u, isActive: !u.isActive })}>
                  {u.isActive ? 'Deactivate' : 'Activate'}
                </Button>
              </li>
            ))}
          </ul>
          <div className="px-4 pb-3"><Pagination page={query.data} onChange={setPageNumber} /></div>
        </Section>
      ))}

      <CreateUserModal open={creating} onClose={() => setCreating(false)} />
      {editing && <EditUserModal user={editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function CreateUserModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const [key, renewKey] = useIdempotencyKey()
  const { register, handleSubmit, reset, formState } = useForm<CreateForm>({ defaultValues: { systemRole: 'StandardUser' } })

  const create = useAction(
    (v: CreateForm) => usersApi.create({ fullName: v.fullName, email: v.email, password: v.password, phone: v.phone || null, systemRole: v.systemRole }, key),
    { success: 'User created.', invalidate: [['users']], onSuccess: () => { renewKey(); reset({ systemRole: 'StandardUser' }); onClose() } },
  )

  return (
    <Modal
      open={open}
      title="New user"
      onClose={onClose}
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button loading={create.isPending} onClick={handleSubmit((v) => create.mutate(v))}>Create user</Button></>}
    >
      <form className="flex flex-col gap-4" onSubmit={handleSubmit((v) => create.mutate(v))} noValidate>
        <Field label="Full name" htmlFor="u-name" error={formState.errors.fullName?.message}>
          <TextInput id="u-name" invalid={!!formState.errors.fullName} {...register('fullName', { required: 'Enter the full name.' })} />
        </Field>
        <Field label="Email" htmlFor="u-email" error={formState.errors.email?.message}>
          <TextInput id="u-email" type="email" invalid={!!formState.errors.email} {...register('email', { required: 'Enter the work email.' })} />
        </Field>
        <Field label="Temporary password" htmlFor="u-pass" hint="At least 8 characters. The person can change it after signing in." error={formState.errors.password?.message}>
          <TextInput id="u-pass" type="password" autoComplete="new-password" invalid={!!formState.errors.password} {...register('password', { required: 'Set a password.', minLength: { value: 8, message: 'Use at least 8 characters.' } })} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Phone" htmlFor="u-phone" hint="Optional."><TextInput id="u-phone" {...register('phone')} /></Field>
          <Field label="System role" htmlFor="u-role">
            <Select id="u-role" {...register('systemRole')}>{(Object.keys(systemRoleLabel) as SystemRole[]).map((r) => <option key={r} value={r}>{systemRoleLabel[r]}</option>)}</Select>
          </Field>
        </div>
      </form>
    </Modal>
  )
}

function EditUserModal({ user, onClose }: { user: User; onClose: () => void }) {
  const { register, handleSubmit, formState } = useForm<{ fullName: string; phone: string }>({ defaultValues: { fullName: user.fullName, phone: user.phone ?? '' } })
  const save = useAction((v: { fullName: string; phone: string }) => usersApi.update(user.id, { fullName: v.fullName, phone: v.phone || null, rowVersion: user.rowVersion }), {
    success: 'User saved.', invalidate: [['users']], onSuccess: onClose,
  })

  return (
    <Modal
      open
      title={`Edit ${user.fullName}`}
      onClose={onClose}
      size="sm"
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button loading={save.isPending} onClick={handleSubmit((v) => save.mutate(v))}>Save</Button></>}
    >
      <form className="flex flex-col gap-4" onSubmit={handleSubmit((v) => save.mutate(v))} noValidate>
        <Field label="Full name" htmlFor="eu-name" error={formState.errors.fullName?.message}>
          <TextInput id="eu-name" invalid={!!formState.errors.fullName} {...register('fullName', { required: 'Enter the full name.' })} />
        </Field>
        <Field label="Phone" htmlFor="eu-phone"><TextInput id="eu-phone" {...register('phone')} /></Field>
        <p className="text-[13px] text-ink-faint">The email is the person's sign-in and cannot be changed here.</p>
      </form>
    </Modal>
  )
}
