import { useQuery } from '@tanstack/react-query'
import { ArrowRightLeft, Crown, UserMinus, UserPlus } from 'lucide-react'
import { useState } from 'react'
import { projectsApi } from '@/api/projects'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Checkbox, Field, Select } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'
import { Spinner } from '@/components/ui/Spinner'
import { UserPicker } from '@/components/ui/UserPicker'
import { useAction } from '@/hooks/useAction'
import { useIdempotencyKey } from '@/hooks/useIdempotencyKey'
import { formatDate } from '@/lib/format'
import { allProjectRoles, projectRoleLabel } from '@/lib/labels'
import type { ProjectPermissions } from '@/lib/permissions'
import { qk } from '@/lib/queryKeys'
import type { ProjectRole } from '@/types/enums/ProjectRole'
import type { Project } from '@/types/projects/Project'
import type { ProjectMember } from '@/types/projects/ProjectMember'
import type { UserSummary } from '@/types/users/UserSummary'

interface Props {
  project: Project
  permissions: ProjectPermissions
  isAdmin: boolean
}

export function ProjectMembersTab({ project, permissions, isAdmin }: Props) {
  const [showInactive, setShowInactive] = useState(false)
  const [adding, setAdding] = useState(false)
  const [replacing, setReplacing] = useState(false)
  const [removing, setRemoving] = useState<ProjectMember | null>(null)
  const [moving, setMoving] = useState<ProjectMember | null>(null)

  const query = useQuery({ queryKey: qk.members(project.id, showInactive), queryFn: () => projectsApi.members(project.id, showInactive) })
  const refresh = [['project', project.id], ['dashboard']]

  const changeRole = useAction(
    (v: { userId: number; role: ProjectRole }) => projectsApi.changeMemberRole(project.id, v.userId, { role: v.role }),
    { success: 'Role updated.', invalidate: refresh },
  )
  const remove = useAction((userId: number) => projectsApi.removeMember(project.id, userId), {
    success: 'Member removed from the project.',
    invalidate: refresh,
    onSuccess: () => setRemoving(null),
  })

  const members = query.data ?? []
  const activeIds = members.filter((m) => m.isActive).map((m) => m.userId)
  const roleOptions = (current: ProjectRole) =>
    allProjectRoles.filter((r) => r !== 'ProjectManager' || isAdmin || current === 'ProjectManager')

  return (
    <div className="pt-5">
      <div className="mb-4 flex flex-wrap items-center gap-3">
        {permissions.canManageMembers && <Checkbox label="Show members who left" checked={showInactive} onChange={(e) => setShowInactive(e.target.checked)} />}
        <div className="ml-auto flex gap-2">
          {isAdmin && <Button variant="secondary" onClick={() => setReplacing(true)}><Crown className="h-4 w-4" aria-hidden /> {project.hasProjectManager ? 'Replace Project Manager' : 'Assign Project Manager'}</Button>}
          {permissions.canManageMembers && project.status !== 'Archived' && <Button onClick={() => setAdding(true)}><UserPlus className="h-4 w-4" aria-hidden /> Add member</Button>}
        </div>
      </div>

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && (members.length === 0 ? (
        <EmptyState title="No members yet" description="Add people to the project and give each one a role." />
      ) : (
        <ul className="card divide-y divide-line-soft px-4">
          {members.map((m) => (
            <li key={m.userId} className="flex flex-wrap items-center gap-3 py-3">
              <Avatar name={m.fullName} size={34} />
              <div className="min-w-0 flex-1">
                <p className={m.isActive ? 'truncate font-medium' : 'truncate font-medium text-ink-faint'}>{m.fullName}</p>
                <p className="truncate text-[13px] text-ink-faint">
                  {m.email}{!m.isActive && m.leftAt ? ` · left on ${formatDate(m.leftAt)}` : ''}
                </p>
              </div>

              {m.isActive && permissions.canManageMembers ? (
                <div className="w-44 shrink-0">
                  <Select
                    aria-label={`Role of ${m.fullName}`}
                    value={m.role}
                    disabled={m.role === 'ProjectManager' && !isAdmin}
                    onChange={(e) => changeRole.mutate({ userId: m.userId, role: e.target.value as ProjectRole })}
                  >
                    {roleOptions(m.role).map((r) => <option key={r} value={r}>{projectRoleLabel[r]}</option>)}
                  </Select>
                </div>
              ) : (
                <span className="text-sm text-ink-soft">{projectRoleLabel[m.role]}</span>
              )}

              {m.isActive && (
                <div className="flex gap-1">
                  {isAdmin && (
                    <Button variant="ghost" size="sm" onClick={() => setMoving(m)} aria-label={`Move ${m.fullName} to another project`} title="Move to another project">
                      <ArrowRightLeft className="h-4 w-4" />
                    </Button>
                  )}
                  {permissions.canManageMembers && (
                    <Button variant="ghost" size="sm" onClick={() => setRemoving(m)} aria-label={`Remove ${m.fullName}`} title="Remove from project">
                      <UserMinus className="h-4 w-4" />
                    </Button>
                  )}
                </div>
              )}
            </li>
          ))}
        </ul>
      ))}

      <AddMemberModal project={project} isAdmin={isAdmin} excludeIds={activeIds} open={adding} onClose={() => setAdding(false)} refresh={refresh} />
      <ReplaceManagerModal project={project} open={replacing} onClose={() => setReplacing(false)} refresh={refresh} />
      <MoveMemberModal project={project} member={moving} onClose={() => setMoving(null)} refresh={refresh} />

      <ConfirmDialog
        open={!!removing}
        title="Remove from project"
        message={`${removing?.fullName ?? ''} loses access to this project. Their comments and completed work stay in the history. Open tasks assigned to them must be reassigned first.`}
        confirmLabel="Remove"
        danger
        loading={remove.isPending}
        onConfirm={() => removing && remove.mutate(removing.userId)}
        onClose={() => setRemoving(null)}
      />
    </div>
  )
}

function AddMemberModal({ project, isAdmin, excludeIds, open, onClose, refresh }: {
  project: Project; isAdmin: boolean; excludeIds: number[]; open: boolean; onClose: () => void; refresh: string[][] | (string | number)[][]
}) {
  const [user, setUser] = useState<UserSummary | null>(null)
  const [role, setRole] = useState<ProjectRole>('Employee')
  const [key, renewKey] = useIdempotencyKey()

  const add = useAction(() => projectsApi.addMember(project.id, { userId: user!.id, role }, key), {
    success: 'Member added.',
    invalidate: refresh as never,
    onSuccess: () => { renewKey(); setUser(null); setRole('Employee'); onClose() },
  })

  const roles = allProjectRoles.filter((r) => r !== 'ProjectManager' || (isAdmin && !project.hasProjectManager))

  return (
    <Modal
      open={open}
      title="Add member"
      onClose={onClose}
      size="sm"
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button disabled={!user} loading={add.isPending} onClick={() => add.mutate()}>Add to project</Button></>}
    >
      <div className="flex flex-col gap-4">
        <Field label="Person"><UserPicker value={user} onChange={setUser} exclude={excludeIds} /></Field>
        <Field label="Role in this project">
          <Select value={role} onChange={(e) => setRole(e.target.value as ProjectRole)}>
            {roles.map((r) => <option key={r} value={r}>{projectRoleLabel[r]}</option>)}
          </Select>
        </Field>
      </div>
    </Modal>
  )
}

function ReplaceManagerModal({ project, open, onClose, refresh }: {
  project: Project; open: boolean; onClose: () => void; refresh: string[][] | (string | number)[][]
}) {
  const [user, setUser] = useState<UserSummary | null>(null)

  const replace = useAction(() => projectsApi.replaceManager(project.id, { userId: user!.id }), {
    success: 'Project Manager updated.',
    invalidate: refresh as never,
    onSuccess: () => { setUser(null); onClose() },
  })

  return (
    <Modal
      open={open}
      title={project.hasProjectManager ? 'Replace Project Manager' : 'Assign Project Manager'}
      onClose={onClose}
      size="sm"
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button disabled={!user} loading={replace.isPending} onClick={() => replace.mutate()}>Confirm</Button></>}
    >
      <div className="flex flex-col gap-3">
        {project.hasProjectManager && (
          <p className="text-sm text-ink-soft">A project has exactly one Project Manager. The current one is removed from the project automatically.</p>
        )}
        <Field label="New Project Manager"><UserPicker value={user} onChange={setUser} /></Field>
      </div>
    </Modal>
  )
}

function MoveMemberModal({ project, member, onClose, refresh }: {
  project: Project; member: ProjectMember | null; onClose: () => void; refresh: string[][] | (string | number)[][]
}) {
  const [targetId, setTargetId] = useState('')
  const [role, setRole] = useState<ProjectRole>('Employee')
  const projects = useQuery({ queryKey: qk.projects({ pageSize: 100, all: true }), queryFn: () => projectsApi.list({ pageSize: 100 }), enabled: !!member })

  const move = useAction(() => projectsApi.transferMember(project.id, member!.userId, { targetProjectId: Number(targetId), role }), {
    success: 'Member moved.',
    invalidate: [...(refresh as never[]), ['projects']] as never,
    onSuccess: () => { setTargetId(''); onClose() },
  })

  return (
    <Modal
      open={!!member}
      title={`Move ${member?.fullName ?? ''}`}
      onClose={onClose}
      size="sm"
      footer={<><Button variant="secondary" onClick={onClose}>Cancel</Button><Button disabled={!targetId} loading={move.isPending} onClick={() => move.mutate()}>Move</Button></>}
    >
      <div className="flex flex-col gap-4">
        <p className="text-sm text-ink-soft">Open tasks must be reassigned first. Tasks and history stay in this project.</p>
        <Field label="Destination project">
          <Select value={targetId} onChange={(e) => setTargetId(e.target.value)}>
            <option value="">Choose a project</option>
            {projects.data?.items.filter((p) => p.id !== project.id && p.status !== 'Archived').map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </Select>
        </Field>
        <Field label="Role there">
          <Select value={role} onChange={(e) => setRole(e.target.value as ProjectRole)}>
            {allProjectRoles.filter((r) => r !== 'ProjectManager').map((r) => <option key={r} value={r}>{projectRoleLabel[r]}</option>)}
          </Select>
        </Field>
      </div>
    </Modal>
  )
}
