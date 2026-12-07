import type { ReactNode } from 'react'

/** Підпис, поле і помилка під ним (класи Bootstrap is-invalid / invalid-feedback). */
export function Field({ label, error, required, hint, children }: {
  label: string
  error?: string[]
  required?: boolean
  hint?: string
  children: ReactNode
}) {
  return (
    <div className="mb-3">
      <label className="form-label fw-semibold">
        {label}{required && <span className="text-danger"> *</span>}
      </label>
      {children}
      {error?.map(e => <div key={e} className="invalid-feedback d-block">{e}</div>)}
      {hint && !error && <div className="form-text">{hint}</div>}
    </div>
  )
}

export function Loading({ text = 'Завантаження…' }: { text?: string }) {
  return (
    <div className="d-flex align-items-center gap-2 text-muted py-3">
      <span className="spinner-border spinner-border-sm" /> {text}
    </div>
  )
}

export function ErrorAlert({ message, onRetry }: { message?: string; onRetry?: () => void }) {
  if (!message) return null
  return (
    <div className="alert alert-danger d-flex justify-content-between align-items-center">
      <span>{message}</span>
      {onRetry && <button className="btn btn-sm btn-outline-danger" onClick={onRetry}>Спробувати ще раз</button>}
    </div>
  )
}

/** Заголовок сторінки з кнопками праворуч. */
export function PageHeader({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
      <h1 className="h3 mb-0">{title}</h1>
      <div className="d-flex gap-2">{children}</div>
    </div>
  )
}
