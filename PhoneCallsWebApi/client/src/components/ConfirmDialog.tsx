interface Props {
  title: string
  message: string
  confirmText?: string
  busy?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** Модальне вікно підтвердження (розмітка Bootstrap, стан — у React, без bootstrap.js). */
export function ConfirmDialog({ title, message, confirmText = 'Видалити', busy, onConfirm, onCancel }: Props) {
  return (
    <>
      <div className="modal d-block" tabIndex={-1} role="dialog" aria-modal="true"
           onKeyDown={e => e.key === 'Escape' && !busy && onCancel()}>
        <div className="modal-dialog modal-dialog-centered">
          <div className="modal-content">
            <div className="modal-header">
              <h5 className="modal-title">{title}</h5>
              <button type="button" className="btn-close" aria-label="Закрити" disabled={busy} onClick={onCancel} />
            </div>
            <div className="modal-body">{message}</div>
            <div className="modal-footer">
              <button type="button" className="btn btn-secondary" disabled={busy} onClick={onCancel}>Скасувати</button>
              <button type="button" className="btn btn-danger" disabled={busy} onClick={onConfirm} autoFocus>
                {busy && <span className="spinner-border spinner-border-sm me-2" />}
                {confirmText}
              </button>
            </div>
          </div>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  )
}
