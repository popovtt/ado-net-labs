import { useState } from 'react'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { useNotify } from '../components/notify'

interface Options<T> {
  /** Запит DELETE до API. */
  remove: (item: T) => Promise<void>
  /** Текст підтвердження, напр. «Видалити абонента «Шевченко О. П.»?» */
  question: (item: T) => string
  /** Повідомлення після успіху. */
  done: string
  /** Що зробити після спроби (зазвичай — перезавантажити список). */
  after: () => void
}

/**
 * Видалення з підтвердженням: ask(item) відкриває діалог, після підтвердження — запит до API.
 * 409 (є пов'язані розмови) та 404 (уже видалено) показуються як повідомлення.
 */
export function useDelete<T>({ remove, question, done, after }: Options<T>) {
  const notify = useNotify()
  const [target, setTarget] = useState<T | null>(null)
  const [busy, setBusy] = useState(false)

  async function confirm() {
    if (target === null) return
    setBusy(true)
    try {
      await remove(target)
      notify(done)
    } catch (e) {
      notify(e instanceof Error ? e.message : String(e), 'danger')
    } finally {
      setBusy(false)
      setTarget(null)
      after()
    }
  }

  const dialog = target === null ? null : (
    <ConfirmDialog title="Підтвердження видалення" message={question(target)} busy={busy}
                   onConfirm={confirm} onCancel={() => setTarget(null)} />
  )

  return { ask: (item: T) => setTarget(() => item), dialog }
}
