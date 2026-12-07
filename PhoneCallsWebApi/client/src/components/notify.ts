import { createContext, useContext } from 'react'

export type NoteKind = 'success' | 'danger'

export const NotifyContext = createContext<(text: string, kind?: NoteKind) => void>(() => {})

/** notify('Абонента додано') або notify('Помилка…', 'danger') */
export const useNotify = () => useContext(NotifyContext)
