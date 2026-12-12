import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Field, TextArea } from '@/components/ui/Field'
import { Modal } from '@/components/ui/Modal'

interface ConfirmDialogProps {
  open: boolean
  title: string
  message?: string
  confirmLabel: string
  danger?: boolean
  /** Ask for a reason (the API requires one for cancel, delete and reject). */
  reasonLabel?: string
  /** The reason may be left empty (for example when rejecting an extension request). */
  reasonOptional?: boolean
  loading?: boolean
  onConfirm: (reason: string) => void
  onClose: () => void
}

export function ConfirmDialog({ open, title, message, confirmLabel, danger, reasonLabel, reasonOptional, loading, onConfirm, onClose }: ConfirmDialogProps) {
  const [reason, setReason] = useState('')
  const [touched, setTouched] = useState(false)
  const reasonMissing = !!reasonLabel && !reasonOptional && reason.trim().length === 0

  const close = () => {
    setReason('')
    setTouched(false)
    onClose()
  }

  const submit = () => {
    setTouched(true)
    if (reasonMissing) return
    onConfirm(reason.trim())
    setReason('')
    setTouched(false)
  }

  return (
    <Modal
      open={open}
      title={title}
      onClose={close}
      size="sm"
      footer={
        <>
          <Button variant="secondary" onClick={close}>Keep as is</Button>
          <Button variant={danger ? 'danger' : 'primary'} loading={loading} onClick={submit}>{confirmLabel}</Button>
        </>
      }
    >
      {message && <p className="mb-3 text-sm text-ink-soft">{message}</p>}
      {reasonLabel && (
        <Field label={reasonLabel} error={touched && reasonMissing ? 'A reason is required.' : undefined}>
          <TextArea rows={3} value={reason} onChange={(e) => setReason(e.target.value)} invalid={touched && reasonMissing} />
        </Field>
      )}
    </Modal>
  )
}
