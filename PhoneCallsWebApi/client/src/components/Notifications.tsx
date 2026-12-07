import { useCallback, useState, type ReactNode } from 'react'
import { NotifyContext, type NoteKind } from './notify'

interface Note { id: number; text: string; kind: NoteKind }

/** Короткі повідомлення («Абонента додано», «Не можна видалити…») у правому верхньому куті. */
export function NotificationsProvider({ children }: { children: ReactNode }) {
  const [notes, setNotes] = useState<Note[]>([])

  const dismiss = useCallback((id: number) => setNotes(list => list.filter(n => n.id !== id)), [])

  const notify = useCallback((text: string, kind: NoteKind = 'success') => {
    const id = Date.now() + Math.random()
    setNotes(list => [...list, { id, text, kind }])
    setTimeout(() => dismiss(id), kind === 'danger' ? 7000 : 3500)
  }, [dismiss])

  return (
    <NotifyContext.Provider value={notify}>
      {children}
      <div className="toast-container position-fixed top-0 end-0 p-3">
        {notes.map(n => (
          <div key={n.id} className={`toast show align-items-center text-bg-${n.kind} border-0`} role="alert">
            <div className="d-flex">
              <div className="toast-body">{n.text}</div>
              <button type="button" className="btn-close btn-close-white me-2 m-auto" aria-label="Закрити"
                      onClick={() => dismiss(n.id)} />
            </div>
          </div>
        ))}
      </div>
    </NotifyContext.Provider>
  )
}

