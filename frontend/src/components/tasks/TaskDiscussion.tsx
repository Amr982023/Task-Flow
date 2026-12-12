import { useQuery } from '@tanstack/react-query'
import { Trash2 } from 'lucide-react'
import { useState } from 'react'
import { tasksApi } from '@/api/tasks'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { TextArea } from '@/components/ui/Field'
import { Spinner } from '@/components/ui/Spinner'
import { useAction } from '@/hooks/useAction'
import { useCurrentUser, useIsAdmin } from '@/hooks/useAuth'
import { useIdempotencyKey } from '@/hooks/useIdempotencyKey'
import { formatRelative } from '@/lib/format'
import { qk } from '@/lib/queryKeys'

export function TaskDiscussion({ taskId, canComment }: { taskId: number; canComment: boolean }) {
  const user = useCurrentUser()
  const isAdmin = useIsAdmin()
  const [text, setText] = useState('')
  const [key, renewKey] = useIdempotencyKey()
  const query = useQuery({ queryKey: qk.taskComments(taskId), queryFn: () => tasksApi.comments(taskId) })

  const add = useAction(() => tasksApi.addComment(taskId, { content: text.trim() }, key), {
    invalidate: [qk.taskComments(taskId) as never],
    onSuccess: () => { setText(''); renewKey() },
  })
  const remove = useAction((id: number) => tasksApi.deleteComment(id), { success: 'Comment deleted.', invalidate: [qk.taskComments(taskId) as never] })

  return (
    <div className="pt-4">
      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && query.data.items.length === 0 && <p className="mb-4 text-sm text-ink-faint">No comments yet.</p>}

      <ul className="space-y-4">
        {query.data?.items.map((c) => (
          <li key={c.id} className="flex gap-3">
            <Avatar name={c.userFullName} size={30} />
            <div className="min-w-0 flex-1">
              <p className="text-sm"><span className="font-medium">{c.userFullName}</span> <span className="text-[13px] text-ink-faint">{formatRelative(c.createdAt)}</span></p>
              <p className="mt-0.5 whitespace-pre-wrap text-sm text-ink-soft">{c.content}</p>
            </div>
            {(c.userId === user?.id || isAdmin) && (
              <button aria-label="Delete comment" title="Delete comment" onClick={() => remove.mutate(c.id)} className="self-start rounded-control p-1.5 text-ink-faint hover:bg-line-soft hover:text-danger">
                <Trash2 className="h-4 w-4" />
              </button>
            )}
          </li>
        ))}
      </ul>

      {canComment && (
        <div className="mt-5 flex flex-col items-end gap-2">
          <TextArea rows={3} placeholder="Write a comment" value={text} onChange={(e) => setText(e.target.value)} aria-label="New comment" />
          <Button disabled={text.trim() === ''} loading={add.isPending} onClick={() => add.mutate()}>Post comment</Button>
        </div>
      )}
    </div>
  )
}
