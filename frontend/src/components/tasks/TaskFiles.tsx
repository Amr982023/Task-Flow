import { useQuery } from '@tanstack/react-query'
import { Download, Paperclip, Trash2 } from 'lucide-react'
import { useRef } from 'react'
import { tasksApi } from '@/api/tasks'
import { Button } from '@/components/ui/Button'
import { ErrorNotice } from '@/components/ui/ErrorNotice'
import { Spinner } from '@/components/ui/Spinner'
import { useAction } from '@/hooks/useAction'
import { formatFileSize, formatRelative } from '@/lib/format'
import { qk } from '@/lib/queryKeys'
import { toast } from '@/stores/toastStore'
import { getErrorMessage } from '@/lib/errors'
import type { TaskAttachment } from '@/types/tasks/TaskAttachment'

interface TaskFilesProps {
  taskId: number
  canUpload: boolean
  canDeleteAny: boolean
  currentUserId: number
}

export function TaskFiles({ taskId, canUpload, canDeleteAny, currentUserId }: TaskFilesProps) {
  const input = useRef<HTMLInputElement>(null)
  const query = useQuery({ queryKey: qk.taskAttachments(taskId), queryFn: () => tasksApi.attachments(taskId) })

  const upload = useAction((file: File) => tasksApi.upload(taskId, file), {
    success: 'File uploaded.',
    invalidate: [qk.taskAttachments(taskId) as never],
  })
  const remove = useAction((id: number) => tasksApi.deleteAttachment(id), { success: 'File removed.', invalidate: [qk.taskAttachments(taskId) as never] })

  const download = async (file: TaskAttachment) => {
    try {
      const blob = await tasksApi.download(file.id)
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = file.fileName
      link.click()
      URL.revokeObjectURL(url)
    } catch (e) {
      toast.error(getErrorMessage(e))
    }
  }

  return (
    <div className="pt-4">
      {canUpload && (
        <div className="mb-4">
          <input
            ref={input}
            type="file"
            className="hidden"
            onChange={(e) => {
              const file = e.target.files?.[0]
              if (file) upload.mutate(file)
              e.target.value = ''
            }}
          />
          <Button variant="secondary" loading={upload.isPending} onClick={() => input.current?.click()}>
            <Paperclip className="h-4 w-4" aria-hidden /> Attach a file
          </Button>
          <p className="mt-1.5 text-[13px] text-ink-faint">Up to 10 MB. Documents, images, spreadsheets and archives.</p>
        </div>
      )}

      {query.isLoading && <Spinner />}
      {query.isError && <ErrorNotice error={query.error} onRetry={() => query.refetch()} />}
      {query.data && query.data.length === 0 && <p className="text-sm text-ink-faint">No files attached.</p>}

      <ul className="divide-y divide-line-soft">
        {query.data?.map((f) => (
          <li key={f.id} className="flex items-center gap-3 py-2.5">
            <Paperclip className="h-4 w-4 shrink-0 text-ink-faint" aria-hidden />
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-medium">{f.fileName}</p>
              <p className="text-[13px] text-ink-faint">{f.uploadedByName} · {formatFileSize(f.fileSize)} · {formatRelative(f.uploadedAt)}</p>
            </div>
            <Button variant="ghost" size="sm" aria-label={`Download ${f.fileName}`} onClick={() => download(f)}><Download className="h-4 w-4" /></Button>
            {(canDeleteAny || f.uploadedBy === currentUserId) && (
              <Button variant="ghost" size="sm" aria-label={`Remove ${f.fileName}`} onClick={() => remove.mutate(f.id)}><Trash2 className="h-4 w-4" /></Button>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
